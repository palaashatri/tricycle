using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Tricycle.Diagnostics;
using Tricycle.IO;
using Tricycle.Media.FFmpeg.Encoding;
using Tricycle.Media.FFmpeg.Models.Config;
using Tricycle.Media.FFmpeg.Models.Jobs;
using Tricycle.Models;
using Tricycle.Models.Jobs;
using Tricycle.Models.Media;
using Tricycle.Models.Presets;
using Tricycle.Utilities;
using HardwareAcceleration = Tricycle.Models.Config.HardwareAcceleration;

namespace Tricycle.Media.FFmpeg
{
    public class MediaTranscoder : FFmpegJobRunnerBase, IMediaTranscoder
    {
        #region Fields

        readonly string _ffmpegFileName;
        readonly Func<IProcess> _processCreator;
        readonly EncoderSupport _encoderSupport;
        PresetAudioBehavior _audioBehavior = PresetAudioBehavior.Transcode;
        TimeSpan _sourceDuration;
        IProcess _process;
        string _lastError;

        #endregion

        #region Constructors

        public MediaTranscoder(string ffmpegFileName,
                               Func<IProcess> processCreator,
                               IConfigManager<FFmpegConfig> configManager,
                               IFFmpegArgumentGenerator argumentGenerator)
            : this(ffmpegFileName, processCreator, configManager, argumentGenerator, null)
        {

        }

        /// <summary>
        /// Creates a transcoder that can resolve hardware accelerated encoders.
        /// </summary>
        /// <param name="ffmpegFileName">The ffmpeg executable.</param>
        /// <param name="processCreator">Creates the ffmpeg process.</param>
        /// <param name="configManager">Provides the ffmpeg configuration.</param>
        /// <param name="argumentGenerator">Generates the ffmpeg arguments.</param>
        /// <param name="encoderSupport">
        /// The encoders available in the local ffmpeg build, or null to use software
        /// encoding for <see cref="HardwareAcceleration.Auto"/>.
        /// </param>
        public MediaTranscoder(string ffmpegFileName,
                               Func<IProcess> processCreator,
                               IConfigManager<FFmpegConfig> configManager,
                               IFFmpegArgumentGenerator argumentGenerator,
                               EncoderSupport encoderSupport)
            : base(configManager, argumentGenerator)
        {
            _ffmpegFileName = ffmpegFileName;
            _processCreator = processCreator;
            _encoderSupport = encoderSupport;
        }

        #endregion

        #region Properties

        public bool IsRunning => _process != null && !_process.HasExited;

        #endregion

        #region Events

        public event Action<TranscodeStatus> StatusChanged;
        public event Action Completed;
        public event Action<string> Failed;

        #endregion

        #region Methods

        #region Public

        public void Start(TranscodeJob job)
        {
            if (job == null)
            {
                throw new ArgumentNullException(nameof(job));
            }

            if (IsRunning)
            {
                throw new InvalidOperationException("A job is already running.");
            }

            string arguments = GenerateArguments(job);
            var startInfo = new ProcessStartInfo()
            {
                CreateNoWindow = true,
                FileName = _ffmpegFileName,
                Arguments = arguments,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };

            _process = _processCreator.Invoke();

            SubscribeToEvents(_process);
            _process.Start(startInfo);

            if (job.SourceInfo != null)
            {
                _sourceDuration = GetOutputDuration(job);
            }
        }

        public void Stop()
        {
            if (!IsRunning)
            {
                throw new InvalidOperationException("No job is running.");
            }

            UnsubscribeFromEvents(_process);

            _process.Kill();
            _process.WaitForExit(500);
            _process.Dispose();

            _process = null;
            _sourceDuration = TimeSpan.Zero;
        }

        #endregion

        #region Protected

        #region Overrides

        protected override FFmpegJob Map(TranscodeJob job, FFmpegConfig config)
        {
            var result = base.Map(job, config);

            result.Format = GetFormatName(job.Format);
            result.Metadata = job.Metadata;

            TimeSpan? duration = null;

            if (job.EndTime.HasValue)
            {
                duration = job.EndTime.Value - (job.StartTime ?? TimeSpan.Zero);
            }

            result.StartTime = job.StartTime;

            // -ss before -i resets the output timestamps, so -to after -i would be relative to
            // the sought position. -t expresses the trimmed length unambiguously.
            if (duration.HasValue && job.StartTime.HasValue)
            {
                result.Duration = duration;
            }
            else if (job.EndTime.HasValue)
            {
                result.EndTime = job.EndTime;
            }

            // This is a workaround for subtitle overlays with MKV reporting an incorrect duration
            if ((job.Format == ContainerFormat.Mkv) && (job.HardSubtitles?.SourceStreamIndex != null))
            {
                result.EndTime = null;
                result.Duration = duration ?? job.SourceInfo.Duration;
            }

            var trueHdStreams =
                from o in job.Streams
                where o.GetType() == typeof(OutputStream)
                join s in job.SourceInfo.Streams.OfType<AudioStreamInfo>() on o.SourceStreamIndex equals s.Index
                where s.Format == AudioFormat.DolbyTrueHd
                select o;

            if (trueHdStreams.Any())
            {
                result.MaxMuxingQueueSize = 1024;
            }

            return result;
        }

        /// <summary>
        /// Applies the audio behaviour of the first content preset found on the video
        /// output streams before the streams are mapped.
        /// </summary>
        protected override IList<MappedStream> MapStreams(FFmpegConfig config, TranscodeJob job)
        {
            _audioBehavior = job.Streams?.OfType<VideoOutputStream>()
                                           .Select(s => s.Preset?.AudioBehavior)
                                           .FirstOrDefault(b => b == PresetAudioBehavior.Copy)
                              ?? PresetAudioBehavior.Transcode;

            try
            {
                return base.MapStreams(config, job);
            }
            finally
            {
                _audioBehavior = PresetAudioBehavior.Transcode;
            }
        }

        protected override MappedStream MapStream(FFmpegConfig config,
                                                  StreamInfo sourceStream,
                                                  OutputStream outputStream)
        {
            var result = base.MapStream(config, sourceStream, outputStream);

            if (result == null)
            {
                switch (outputStream)
                {
                    case AudioOutputStream audioOutput:
                        if (sourceStream is AudioStreamInfo audioInput)
                        {
                            result = MapAudioStream(config, audioInput, audioOutput);
                        }
                        else
                        {
                            throw GetStreamMismatchException(nameof(sourceStream), nameof(outputStream));
                        }
                        break;
                    case SubtitleOutputStream subtitleOutput:
                        if (sourceStream is SubtitleStreamInfo subtitleInput)
                        {
                            result = MapSubtitleStream(config, subtitleInput, subtitleOutput);
                        }
                        else
                        {
                            throw GetStreamMismatchException(nameof(sourceStream), nameof(outputStream));
                        }
                        break;
                    default:
                        result = MapPassthruStream(sourceStream, outputStream);
                        break;
                }
            }

            if (result != null)
            {
                result.Metadata = outputStream.Metadata;

                if (outputStream.IsDefault.HasValue)
                {
                    result.Disposition = outputStream.IsDefault.Value ? "default" : "0";
                }
            }

            return result;
        }

        protected override MappedVideoStream MapVideoStream(FFmpegConfig config,
                                                            VideoStreamInfo sourceStream,
                                                            VideoOutputStream outputStream)
        {
            var result = base.MapVideoStream(config, sourceStream, outputStream);

            result.Codec = GetVideoCodec(config, sourceStream, outputStream);
            result.Tag = outputStream.Tag;

            ConfigureColorTags(result, sourceStream, outputStream);

            return result;
        }

        #endregion

        protected virtual string GetFormatName(ContainerFormat format)
        {
            switch (format)
            {
                case ContainerFormat.Mkv:
                    return "matroska";
                case ContainerFormat.Mp4:
                    return "mp4";
                default:
                    throw new NotSupportedException($"The container format {format} is not supported.");
            }
        }

        protected virtual Codec GetVideoCodec(FFmpegConfig config,
                                              VideoStreamInfo sourceStream,
                                              VideoOutputStream outputStream)
        {
            VideoFormat format = outputStream.Format;
            VideoCodec codec = config?.Video?.Codecs?.GetValueOrDefault(format);
            HardwareEncoder encoder = ResolveEncoder(format, outputStream.HardwareAcceleration);
            Codec result = VideoCodecFactory.Create(encoder, outputStream.Quality, codec?.Preset, outputStream.MaxBitrate);

            if (outputStream.DynamicRange == DynamicRange.High)
            {
                if (outputStream.Format != VideoFormat.Hevc)
                {
                    throw new NotSupportedException($"HDR is not supported with the video format {outputStream.Format}.");
                }
            }

            if (result is X265Codec x265)
            {
                var options = new List<Option>();

                if ((outputStream.DynamicRange == DynamicRange.High) && outputStream.CopyHdrMetadata)
                {
                    if (sourceStream.MasterDisplayProperties != null)
                    {
                        var properties = sourceStream.MasterDisplayProperties;
                        var value = string.Format("\"G{0}B{1}R{2}WP{3}L({4},{5})\"",
                                                  properties.Green,
                                                  properties.Blue,
                                                  properties.Red,
                                                  properties.WhitePoint,
                                                  properties.Luminance.Max,
                                                  properties.Luminance.Min);

                        options.Add(new Option("master-display", value));
                    }

                    if (sourceStream.LightLevelProperties != null)
                    {
                        var properties = sourceStream.LightLevelProperties;

                        options.Add(new Option("max-cll", $"\"{properties.MaxCll},{properties.MaxFall}\""));
                    }
                }

                if (outputStream.Preset?.EncoderOptions != null)
                {
                    foreach (var pair in outputStream.Preset.EncoderOptions)
                    {
                        options.Add(new Option(pair.Key, pair.Value));
                    }
                }

                x265.Options = options;
            }

            return result;
        }

        /// <summary>
        /// Resolves the encoder to use for a video format and acceleration preference.
        /// Falls back to the software encoder when the requested hardware is not
        /// available.
        /// </summary>
        protected virtual HardwareEncoder ResolveEncoder(VideoFormat format, HardwareAcceleration acceleration)
        {
            HardwareEncoder software = HardwareEncoderExtensions.GetSoftwareEncoder(format);

            if (_encoderSupport == null)
            {
                return software;
            }

            return _encoderSupport.Select(format, acceleration) ?? software;
        }

        /// <summary>
        /// Sets the stream-level colour tags of the output. HDR tags are emitted for
        /// every encoder (not just x265), wide gamut SDR keeps its source tags, and
        /// tone mapped output is tagged as BT.709 SDR.
        /// </summary>
        protected virtual void ConfigureColorTags(MappedVideoStream stream,
                                                  VideoStreamInfo sourceStream,
                                                  VideoOutputStream outputStream)
        {
            if (stream == null)
            {
                return;
            }

            if (outputStream.Tonemap)
            {
                // The tone map chain produces BT.709 SDR.
                stream.ColorPrimaries = "bt709";
                stream.ColorTransfer = "bt709";
                stream.ColorSpace = "bt709";
                stream.ColorRange = "tv";

                return;
            }

            ColorInfo color = sourceStream.Color ?? new ColorInfo();

            if (outputStream.DynamicRange == DynamicRange.High)
            {
                stream.ColorPrimaries = GetColorValue(color.Primaries, "bt2020");
                stream.ColorTransfer = GetHdrTransfer(color);
                stream.ColorSpace = GetColorValue(color.Space, "bt2020nc");
                stream.ColorRange = GetColorRange(color.Range);
            }
            else if (sourceStream.IsWideColorGamut)
            {
                // Wide gamut SDR must not be tagged as plain BT.709. An HDR transfer
                // is dropped because the output is SDR (it should have been tone
                // mapped instead).
                stream.ColorPrimaries = color.Primaries;
                stream.ColorTransfer = color.HasHdrTransfer() ? null : color.Transfer;
                stream.ColorSpace = color.Space;
                stream.ColorRange = GetColorRange(color.Range);
            }
        }

        /// <summary>
        /// Gets the HDR transfer to write for a source: HLG is preserved, everything
        /// else is tagged as PQ.
        /// </summary>
        protected virtual string GetHdrTransfer(ColorInfo color)
        {
            return color?.IsHlgTransfer() == true ? "arib-std-b67" : "smpte2084";
        }

        /// <summary>
        /// Normalizes a colour range for ffmpeg: full range is "pc", everything else
        /// (including unknown) is limited range "tv".
        /// </summary>
        protected virtual string GetColorRange(string range)
        {
            switch (ColorInfo.Normalize(range))
            {
                case "pc":
                case "full":
                case "jpeg":
                    return "pc";
                default:
                    return "tv";
            }
        }

        protected virtual string GetColorValue(string value, string defaultValue)
        {
            return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
        }

        protected virtual string GetVideoCodecName(VideoFormat format)
        {
            switch (format)
            {
                case VideoFormat.Avc:
                    return "libx264";
                case VideoFormat.Hevc:
                    return "libx265";
                default:
                    throw new NotSupportedException($"The video format {format} is not supported.");
            }
        }

        protected virtual MappedStream MapPassthruStream(StreamInfo sourceStream, OutputStream outputStream)
        {
            return new MappedStream(sourceStream.StreamType, GetStreamInput(sourceStream))
            {
                Codec = new Codec("copy")
            };
        }

        protected virtual MappedAudioStream MapAudioStream(FFmpegConfig config,
                                                           AudioStreamInfo sourceStream,
                                                           AudioOutputStream outputStream)
        {
            if (_audioBehavior == PresetAudioBehavior.Copy)
            {
                return new MappedAudioStream()
                {
                    Input = GetStreamInput(sourceStream),
                    Codec = new Codec("copy")
                };
            }

            var result = new MappedAudioStream()
            {
                Input = GetStreamInput(sourceStream),
                Codec = new Codec(GetAudioCodecName(config, outputStream.Format))
            };

            if (outputStream.Mixdown.HasValue)
            {
                result.ChannelCount = AudioUtility.GetChannelCount(outputStream.Mixdown.Value);
            }

            if (outputStream.Quality.HasValue)
            {
                result.Bitrate = $"{outputStream.Quality:0}k";
            }

            return result;
        }

        protected virtual MappedStream MapSubtitleStream(FFmpegConfig config,
                                                         SubtitleStreamInfo sourceStream,
                                                         SubtitleOutputStream outputStream)
        {
            return new MappedStream(StreamType.Subtitle)
            {
                Input = GetStreamInput(sourceStream),
                Codec = new Codec(GetSubtitleCodecName(config, outputStream.Format))
            };
        }

        #endregion

        #region Private

        static TimeSpan GetOutputDuration(TranscodeJob job)
        {
            TimeSpan result = job.SourceInfo.Duration;

            if (job.EndTime.HasValue)
            {
                result = job.EndTime.Value - (job.StartTime ?? TimeSpan.Zero);
            }
            else if (job.StartTime.HasValue)
            {
                result -= job.StartTime.Value;
            }

            return result > TimeSpan.Zero ? result : job.SourceInfo.Duration;
        }

        string GetAudioCodecName(FFmpegConfig config, AudioFormat format)
        {
            string result = config?.Audio?.Codecs?.GetValueOrDefault(format)?.Name;

            if (result == null)
            {
                throw new NotSupportedException($"The audio format {format} is not supported.");
            }

            return result;
        }

        string GetSubtitleCodecName(FFmpegConfig config, SubtitleFormat format)
        {
            string result = config?.Subtitles?.Codecs?.GetValueOrDefault(format)?.Name;

            if (result == null)
            {
                throw new NotSupportedException($"The subtitle format {format} is not supported.");
            }

            return result;
        }

        void SubscribeToEvents(IProcess process)
        {
            process.ErrorDataReceived += OnErrorDataReceived;
            process.Exited += OnExited;
        }

        void UnsubscribeFromEvents(IProcess process)
        {
            process.ErrorDataReceived -= OnErrorDataReceived;
            process.Exited -= OnExited;
        }

        void OnErrorDataReceived(string data)
        {
            if (string.IsNullOrWhiteSpace(data))
            {
                return;
            }

            var matches = Regex.Matches(data, @"(?<key>[^\s]+)\s*=\s*(?<value>[^\s]+)");

            if (matches.Count < 1)
            {
                if (!Regex.IsMatch(data, @"conversion\s+failed", RegexOptions.IgnoreCase) || (_lastError == null))
                {
                    _lastError = data;
                }
                
                return;
            }

            var status = new TranscodeStatus();

            foreach (Match match in matches)
            {
                var key = match.Groups["key"].Value;
                var value = match.Groups["value"].Value;

                switch (key?.ToLower())
                {
                    case "fps":
                        status.FramesPerSecond =
                            double.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var fps)
                            ? fps
                            : default;
                        break;
                    case "size":
                        status.Size = TryParseSize(value, out var size) ? size : default;
                        break;
                    case "speed":
                        var val = value?.Replace("x", string.Empty);
                        status.Speed =
                            double.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out var speed)
                            ? speed
                            : default;
                        break;
                    case "time":
                        status.Time =
                            TimeSpan.TryParse(value, CultureInfo.InvariantCulture, out var time)
                            ? time
                            : default;
                        break;
                }
            }

            if (status.Time == TimeSpan.Zero)
            {
                return;
            }

            if (_sourceDuration > TimeSpan.Zero)
            {
                status.Percent = status.Time.TotalMilliseconds / _sourceDuration.TotalMilliseconds;

                if (status.Speed > 0)
                {
                    status.Eta = CalculateEta(status.Time, _sourceDuration, status.Speed);
                }
            }

            if ((status.Percent > 0) && (status.Size > 0))
            {
                status.EstimatedTotalSize = CalculateEstimatedTotalSize(status.Percent, status.Size);
            }

            StatusChanged?.Invoke(status);
        }

        void OnExited()
        {
            // This is a workaround for a bug in the .NET code.
            // See https://stackoverflow.com/a/25772586/9090758 for more details.
            _process.WaitForExit();

            if (_process.ExitCode == 0)
            {
                Completed?.Invoke();
            }
            else
            {
                Failed?.Invoke(_lastError);
            }
  
            _process.Dispose();

            _process = null;
            _sourceDuration = TimeSpan.Zero;
        }

        bool TryParseSize(string size, out long result)
        {
            bool success = false;
            result = 0;

            if (!string.IsNullOrWhiteSpace(size))
            {
                var match = Regex.Match(size, @"(?<amount>\d+(\.\d+)?)(?<unit>\w+)");

                if (match.Success &&
                    double.TryParse(match.Groups["amount"].Value,
                                    NumberStyles.Any,
                                    CultureInfo.InvariantCulture,
                                    out var amount))
                {
                    string unit = match.Groups["unit"].Value;
                    int exponent = 0;

                    switch (unit?.ToLower())
                    {
                        case "kb":
                            exponent = 10;
                            break;
                        case "mb":
                            exponent = 20;
                            break;
                        case "gb":
                            exponent = 30;
                            break;
                    }

                    result = (long)Math.Round(amount * Math.Pow(2, exponent));
                    success = true;
                }
            }

            return success;
        }

        TimeSpan CalculateEta(TimeSpan timeComplete, TimeSpan totalTime, double speed)
        {
            // FFmpeg reports progress with centisecond precision, so an ETA with
            // sub-millisecond precision is meaningless. Round to milliseconds to
            // avoid floating-point noise (and to keep the value stable/displayable).
            double seconds = (totalTime - timeComplete).TotalSeconds / speed;

            return TimeSpan.FromMilliseconds(Math.Round(seconds * 1000));
        }

        long CalculateEstimatedTotalSize(double percent, long size)
        {
            return (long)Math.Round(size / percent);
        }

        #endregion

        #endregion
    }
}
