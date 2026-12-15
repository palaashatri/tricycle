using System;
using System.Linq;
using Tricycle.Models.Media;

namespace Tricycle.Models.Presets
{
    /// <summary>
    /// Conditions that decide whether a preset fits a piece of media.
    /// Every condition is optional; a set with no conditions matches any media that
    /// contains a video stream. Resolution, audio track count and duration bounds are
    /// inclusive.
    /// </summary>
    public class MatchConditions
    {
        /// <summary>Gets or sets the minimum display width in pixels (inclusive).</summary>
        public int? MinWidth { get; set; }

        /// <summary>Gets or sets the maximum display width in pixels (inclusive).</summary>
        public int? MaxWidth { get; set; }

        /// <summary>Gets or sets the minimum display height in pixels (inclusive).</summary>
        public int? MinHeight { get; set; }

        /// <summary>Gets or sets the maximum display height in pixels (inclusive).</summary>
        public int? MaxHeight { get; set; }

        /// <summary>Gets or sets whether the video must be HDR (or must not be, when false).</summary>
        public bool? Hdr { get; set; }

        /// <summary>Gets or sets whether the video must use a wide colour gamut.</summary>
        public bool? WideColorGamut { get; set; }

        /// <summary>Gets or sets the minimum number of audio tracks (inclusive).</summary>
        public int? MinAudioTrackCount { get; set; }

        /// <summary>Gets or sets the maximum number of audio tracks (inclusive).</summary>
        public int? MaxAudioTrackCount { get; set; }

        /// <summary>Gets or sets the minimum duration (inclusive).</summary>
        public TimeSpan? MinDuration { get; set; }

        /// <summary>Gets or sets the maximum duration (inclusive).</summary>
        public TimeSpan? MaxDuration { get; set; }

        /// <summary>
        /// Whether <paramref name="media"/> satisfies every condition. The first video
        /// stream is used for the video conditions.
        /// </summary>
        public bool Matches(MediaInfo media)
        {
            if (media == null)
            {
                throw new ArgumentNullException(nameof(media));
            }

            var video = media.Streams?.OfType<VideoStreamInfo>().FirstOrDefault();

            if (video == null)
            {
                return false;
            }

            var dimensions = video.Dimensions;

            if (MinWidth.HasValue && dimensions.Width < MinWidth.Value)
            {
                return false;
            }
            if (MaxWidth.HasValue && dimensions.Width > MaxWidth.Value)
            {
                return false;
            }
            if (MinHeight.HasValue && dimensions.Height < MinHeight.Value)
            {
                return false;
            }
            if (MaxHeight.HasValue && dimensions.Height > MaxHeight.Value)
            {
                return false;
            }
            if (Hdr.HasValue && video.IsHdr != Hdr.Value)
            {
                return false;
            }
            if (WideColorGamut.HasValue && video.IsWideColorGamut != WideColorGamut.Value)
            {
                return false;
            }

            int audioTrackCount = media.Streams?.OfType<AudioStreamInfo>().Count() ?? 0;

            if (MinAudioTrackCount.HasValue && audioTrackCount < MinAudioTrackCount.Value)
            {
                return false;
            }
            if (MaxAudioTrackCount.HasValue && audioTrackCount > MaxAudioTrackCount.Value)
            {
                return false;
            }
            if (MinDuration.HasValue && media.Duration < MinDuration.Value)
            {
                return false;
            }
            if (MaxDuration.HasValue && media.Duration > MaxDuration.Value)
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// How specific these conditions are. The number of configured conditions is
        /// used to prefer the most specific preset when several match.
        /// </summary>
        public int Score()
        {
            int result = 0;

            if (MinWidth.HasValue) result++;
            if (MaxWidth.HasValue) result++;
            if (MinHeight.HasValue) result++;
            if (MaxHeight.HasValue) result++;
            if (Hdr.HasValue) result++;
            if (WideColorGamut.HasValue) result++;
            if (MinAudioTrackCount.HasValue) result++;
            if (MaxAudioTrackCount.HasValue) result++;
            if (MinDuration.HasValue) result++;
            if (MaxDuration.HasValue) result++;

            return result;
        }
    }
}
