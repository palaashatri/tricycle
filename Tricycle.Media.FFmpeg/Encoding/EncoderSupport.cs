using System;
using System.Collections.Generic;
using System.Linq;
using Tricycle.Models;
using Tricycle.Models.Config;

namespace Tricycle.Media.FFmpeg.Encoding
{
    /// <summary>
    /// The video encoders provided by a local ffmpeg build. Instances are created by
    /// parsing the output of <c>ffmpeg -encoders</c> with <see cref="Parse"/>.
    /// </summary>
    public class EncoderSupport
    {
        readonly HashSet<HardwareEncoder> _available;

        /// <summary>Creates an empty set (no encoders available).</summary>
        public EncoderSupport()
            : this(null)
        {

        }

        /// <summary>Creates a set from <paramref name="availableEncoders"/>.</summary>
        public EncoderSupport(IEnumerable<HardwareEncoder> availableEncoders)
        {
            _available = new HashSet<HardwareEncoder>(availableEncoders ?? Enumerable.Empty<HardwareEncoder>());
        }

        /// <summary>Gets all available encoders in a stable order (software first).</summary>
        public IReadOnlyList<HardwareEncoder> AvailableEncoders =>
            HardwareEncoderExtensions.AllEncoders.Where(_available.Contains).ToList();

        /// <summary>Whether <paramref name="encoder"/> is available.</summary>
        public bool Has(HardwareEncoder encoder)
        {
            return _available.Contains(encoder);
        }

        /// <summary>
        /// Picks an encoder for a video format.
        /// </summary>
        /// <param name="format">The video format to encode.</param>
        /// <param name="acceleration">The requested hardware acceleration.</param>
        /// <returns>
        /// The selected encoder, or null when the requested hardware is not available
        /// (the caller decides whether to fall back). <see cref="HardwareAcceleration.Auto"/>
        /// prefers NVENC, then VideoToolbox, then Quick Sync, then software.
        /// </returns>
        public HardwareEncoder? Select(VideoFormat format, HardwareAcceleration acceleration)
        {
            switch (acceleration)
            {
                case HardwareAcceleration.None:
                    return HasSoftware(format);
                case HardwareAcceleration.Auto:
                    foreach (var candidate in GetAutoPreference(format))
                    {
                        if (Has(candidate))
                        {
                            return candidate;
                        }
                    }

                    return HasSoftware(format);
                default:
                    var encoder = HardwareEncoderExtensions.GetHardwareEncoder(format, acceleration);
                    return Has(encoder) ? encoder : (HardwareEncoder?)null;
            }
        }

        /// <summary>
        /// Parses the output of <c>ffmpeg -encoders</c>. Only video encoders Tricycle
        /// knows how to drive are considered; header lines and unknown encoders are
        /// ignored.
        /// </summary>
        /// <param name="ffmpegEncodersOutput">The text printed by <c>ffmpeg -encoders</c>.</param>
        /// <returns>The encoders found in the output.</returns>
        public static EncoderSupport Parse(string ffmpegEncodersOutput)
        {
            var available = new List<HardwareEncoder>();

            if (string.IsNullOrWhiteSpace(ffmpegEncodersOutput))
            {
                return new EncoderSupport(available);
            }

            var encodersByName = HardwareEncoderExtensions.AllEncoders.ToDictionary(e => e.GetName(),
                                                                                     StringComparer.OrdinalIgnoreCase);
            var lines = ffmpegEncodersOutput.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var line in lines)
            {
                var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

                if (parts.Length < 2)
                {
                    continue;
                }

                // ffmpeg prints " V....D libx264  ..."; the first flag is the media type.
                if ((parts[0].Length == 0) || (char.ToUpperInvariant(parts[0][0]) != 'V'))
                {
                    continue;
                }

                if (encodersByName.TryGetValue(parts[1], out var encoder) && !available.Contains(encoder))
                {
                    available.Add(encoder);
                }
            }

            return new EncoderSupport(available);
        }

        HardwareEncoder? HasSoftware(VideoFormat format)
        {
            var software = HardwareEncoderExtensions.GetSoftwareEncoder(format);

            return Has(software) ? software : (HardwareEncoder?)null;
        }

        static IEnumerable<HardwareEncoder> GetAutoPreference(VideoFormat format)
        {
            yield return HardwareEncoderExtensions.GetHardwareEncoder(format, HardwareAcceleration.Nvenc);
            yield return HardwareEncoderExtensions.GetHardwareEncoder(format, HardwareAcceleration.VideoToolbox);
            yield return HardwareEncoderExtensions.GetHardwareEncoder(format, HardwareAcceleration.Qsv);
        }
    }
}
