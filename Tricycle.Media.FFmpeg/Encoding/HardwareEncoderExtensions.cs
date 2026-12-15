using System;
using System.Collections.Generic;
using Tricycle.Models;
using Tricycle.Models.Config;

namespace Tricycle.Media.FFmpeg.Encoding
{
    /// <summary>
    /// Metadata and preset mapping for <see cref="HardwareEncoder"/> values.
    /// </summary>
    public static class HardwareEncoderExtensions
    {
        static readonly HardwareEncoder[] ALL_ENCODERS =
        {
            HardwareEncoder.LibX264,
            HardwareEncoder.LibX265,
            HardwareEncoder.H264Nvenc,
            HardwareEncoder.HevcNvenc,
            HardwareEncoder.H264Qsv,
            HardwareEncoder.HevcQsv,
            HardwareEncoder.H264VideoToolbox,
            HardwareEncoder.HevcVideoToolbox
        };

        static readonly IReadOnlyList<HardwareEncoder> ALL_ENCODERS_READONLY = Array.AsReadOnly(ALL_ENCODERS);

        /// <summary>Every encoder in a stable order (software first).</summary>
        public static IReadOnlyList<HardwareEncoder> AllEncoders => ALL_ENCODERS_READONLY;

        /// <summary>The ffmpeg encoder name (for example "hevc_nvenc").</summary>
        public static string GetName(this HardwareEncoder encoder)
        {
            switch (encoder)
            {
                case HardwareEncoder.LibX264:
                    return "libx264";
                case HardwareEncoder.LibX265:
                    return "libx265";
                case HardwareEncoder.H264Nvenc:
                    return "h264_nvenc";
                case HardwareEncoder.HevcNvenc:
                    return "hevc_nvenc";
                case HardwareEncoder.H264Qsv:
                    return "h264_qsv";
                case HardwareEncoder.HevcQsv:
                    return "hevc_qsv";
                case HardwareEncoder.H264VideoToolbox:
                    return "h264_videotoolbox";
                case HardwareEncoder.HevcVideoToolbox:
                    return "hevc_videotoolbox";
                default:
                    throw new ArgumentOutOfRangeException(nameof(encoder));
            }
        }

        /// <summary>The video format this encoder produces.</summary>
        public static VideoFormat GetVideoFormat(this HardwareEncoder encoder)
        {
            switch (encoder)
            {
                case HardwareEncoder.LibX264:
                case HardwareEncoder.H264Nvenc:
                case HardwareEncoder.H264Qsv:
                case HardwareEncoder.H264VideoToolbox:
                    return VideoFormat.Avc;
                case HardwareEncoder.LibX265:
                case HardwareEncoder.HevcNvenc:
                case HardwareEncoder.HevcQsv:
                case HardwareEncoder.HevcVideoToolbox:
                    return VideoFormat.Hevc;
                default:
                    throw new ArgumentOutOfRangeException(nameof(encoder));
            }
        }

        /// <summary>The acceleration family this encoder belongs to.</summary>
        public static HardwareAcceleration GetAcceleration(this HardwareEncoder encoder)
        {
            switch (encoder)
            {
                case HardwareEncoder.LibX264:
                case HardwareEncoder.LibX265:
                    return HardwareAcceleration.None;
                case HardwareEncoder.H264Nvenc:
                case HardwareEncoder.HevcNvenc:
                    return HardwareAcceleration.Nvenc;
                case HardwareEncoder.H264Qsv:
                case HardwareEncoder.HevcQsv:
                    return HardwareAcceleration.Qsv;
                case HardwareEncoder.H264VideoToolbox:
                case HardwareEncoder.HevcVideoToolbox:
                    return HardwareAcceleration.VideoToolbox;
                default:
                    throw new ArgumentOutOfRangeException(nameof(encoder));
            }
        }

        /// <summary>Whether this encoder uses dedicated hardware.</summary>
        public static bool IsHardware(this HardwareEncoder encoder)
        {
            return encoder.GetAcceleration() != HardwareAcceleration.None;
        }

        /// <summary>The software encoder for a video format.</summary>
        public static HardwareEncoder GetSoftwareEncoder(VideoFormat format)
        {
            switch (format)
            {
                case VideoFormat.Avc:
                    return HardwareEncoder.LibX264;
                case VideoFormat.Hevc:
                    return HardwareEncoder.LibX265;
                default:
                    throw new NotSupportedException($"The video format {format} is not supported.");
            }
        }

        /// <summary>The hardware encoder for a video format and acceleration family.</summary>
        public static HardwareEncoder GetHardwareEncoder(VideoFormat format, HardwareAcceleration acceleration)
        {
            switch (acceleration)
            {
                case HardwareAcceleration.Nvenc:
                    return format == VideoFormat.Hevc ? HardwareEncoder.HevcNvenc : HardwareEncoder.H264Nvenc;
                case HardwareAcceleration.Qsv:
                    return format == VideoFormat.Hevc ? HardwareEncoder.HevcQsv : HardwareEncoder.H264Qsv;
                case HardwareAcceleration.VideoToolbox:
                    return format == VideoFormat.Hevc ? HardwareEncoder.HevcVideoToolbox : HardwareEncoder.H264VideoToolbox;
                default:
                    return GetSoftwareEncoder(format);
            }
        }

        /// <summary>
        /// Maps a configured preset name to the name understood by the encoder.
        /// VideoToolbox has no preset option, so null is returned for it.
        /// </summary>
        public static string GetPresetName(this HardwareEncoder encoder, string preset)
        {
            if (string.IsNullOrWhiteSpace(preset))
            {
                return null;
            }

            if (encoder.GetAcceleration() == HardwareAcceleration.Nvenc)
            {
                return GetNvencPreset(preset);
            }

            if (encoder.GetAcceleration() == HardwareAcceleration.VideoToolbox)
            {
                return null;
            }

            return preset;
        }

        /// <summary>
        /// Maps an x264/x265 preset name to the equivalent NVENC preset
        /// (p1 is fastest, p7 is slowest).
        /// </summary>
        public static string GetNvencPreset(string preset)
        {
            switch (preset?.Trim().ToLowerInvariant())
            {
                case "ultrafast":
                case "superfast":
                    return "p1";
                case "veryfast":
                    return "p2";
                case "faster":
                    return "p3";
                case "fast":
                    return "p4";
                case "medium":
                    return "p5";
                case "slow":
                    return "p6";
                case "slower":
                case "veryslow":
                case "placebo":
                    return "p7";
                default:
                    return null;
            }
        }
    }
}
