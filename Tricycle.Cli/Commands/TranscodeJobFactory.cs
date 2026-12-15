using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Tricycle.Models;
using Tricycle.Models.Jobs;
using Tricycle.Models.Media;

namespace Tricycle.Cli.Commands
{
    /// <summary>
    /// Builds a <see cref="TranscodeJob"/> from inspected media and command-line options.
    /// </summary>
    public sealed class TranscodeJobFactory
    {
        public TranscodeJob Create(MediaInfo mediaInfo, TranscodeOptions options)
        {
            if (mediaInfo == null)
            {
                throw new ArgumentNullException(nameof(mediaInfo));
            }

            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            VideoStreamInfo videoStream = mediaInfo.Streams?.OfType<VideoStreamInfo>().FirstOrDefault();

            if (videoStream == null)
            {
                throw new CliException($"'{mediaInfo.FileName}' does not contain a video stream");
            }

            if (options.StartTime.HasValue &&
                options.EndTime.HasValue &&
                options.EndTime.Value <= options.StartTime.Value)
            {
                throw new CliException("--end must be greater than --start");
            }

            var result = new TranscodeJob()
            {
                SourceInfo = mediaInfo,
                OutputFileName = options.Output,
                Format = GetContainerFormat(options.Output),
                StartTime = options.StartTime,
                EndTime = options.EndTime,
                Streams = new List<OutputStream>(),
                Metadata = options.Metadata?.Count > 0
                    ? new Dictionary<string, string>(options.Metadata)
                    : null
            };

            result.Streams.Add(new VideoOutputStream()
            {
                SourceStreamIndex = videoStream.Index,
                Format = options.Codec,
                Quality = options.Quality,
                MaxBitrate = options.Bitrate
            });

            foreach (AudioStreamInfo audioStream in mediaInfo.Streams.OfType<AudioStreamInfo>())
            {
                if (options.AudioCopy)
                {
                    result.Streams.Add(new OutputStream()
                    {
                        SourceStreamIndex = audioStream.Index
                    });
                }
                else
                {
                    result.Streams.Add(new AudioOutputStream()
                    {
                        SourceStreamIndex = audioStream.Index,
                        Format = AudioFormat.Aac,
                        Mixdown = AudioMixdown.Stereo,
                        Quality = TranscodeOptions.DefaultAudioQuality
                    });
                }
            }

            return result;
        }

        /// <summary>
        /// Maps an output file name to a container format.
        /// </summary>
        /// <exception cref="CliException">The extension is not supported.</exception>
        public static ContainerFormat GetContainerFormat(string fileName)
        {
            string extension = Path.GetExtension(fileName ?? string.Empty)?.ToLowerInvariant();

            switch (extension)
            {
                case ".mp4":
                case ".m4v":
                    return ContainerFormat.Mp4;
                case ".mkv":
                    return ContainerFormat.Mkv;
                default:
                    throw new CliException(
                        $"unsupported output file extension '{extension}' (expected .mp4 or .mkv)");
            }
        }
    }
}
