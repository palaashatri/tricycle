using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Tricycle.Models.Media;

namespace Tricycle.Cli.Commands
{
    /// <summary>
    /// Renders media information as text or as a <see cref="ProbeResult"/> for JSON output.
    /// </summary>
    public static class ProbeFormatter
    {
        public static ProbeResult ToResult(MediaInfo media)
        {
            if (media == null)
            {
                throw new ArgumentNullException(nameof(media));
            }

            return new ProbeResult()
            {
                FileName = media.FileName,
                FormatName = media.FormatName,
                Duration = TimeCode.Format(media.Duration),
                Streams = media.Streams?.Select(Map).ToList() ?? new List<ProbeStreamResult>()
            };
        }

        public static string FormatText(MediaInfo media)
        {
            if (media == null)
            {
                throw new ArgumentNullException(nameof(media));
            }

            var builder = new StringBuilder();

            builder.AppendLine($"File: {media.FileName}");
            builder.AppendLine($"Format: {media.FormatName}");
            builder.AppendLine($"Duration: {TimeCode.Format(media.Duration)}");
            builder.AppendLine("Streams:");

            if (media.Streams?.Count > 0)
            {
                foreach (StreamInfo stream in media.Streams)
                {
                    builder.AppendLine($"  {FormatStream(stream)}");
                }
            }
            else
            {
                builder.AppendLine("  none");
            }

            return builder.ToString().TrimEnd();
        }

        static ProbeStreamResult Map(StreamInfo stream)
        {
            var result = new ProbeStreamResult()
            {
                Index = stream.Index,
                Type = stream.StreamType.ToString().ToLowerInvariant(),
                Codec = stream.FormatName,
                Language = stream.Language
            };

            switch (stream)
            {
                case VideoStreamInfo video:
                    result.Width = video.Dimensions.Width;
                    result.Height = video.Dimensions.Height;
                    result.BitDepth = video.BitDepth;
                    result.DynamicRange = video.DynamicRange.ToString();
                    break;
                case AudioStreamInfo audio:
                    result.Channels = audio.ChannelCount;
                    result.AudioFormat = audio.Format?.ToString();
                    break;
                case SubtitleStreamInfo subtitle:
                    result.SubtitleType = subtitle.SubtitleType.ToString();
                    result.SubtitleFormat = subtitle.Format?.ToString();
                    break;
            }

            return result;
        }

        static string FormatStream(StreamInfo stream)
        {
            string language = string.IsNullOrWhiteSpace(stream.Language)
                ? string.Empty
                : $" [{stream.Language}]";

            switch (stream)
            {
                case VideoStreamInfo video:
                    return $"Video #{video.Index}: {video.FormatName} " +
                           $"{video.Dimensions} {video.BitDepth}-bit {video.DynamicRange}{language}";
                case AudioStreamInfo audio:
                    return $"Audio #{audio.Index}: {audio.FormatName} " +
                           $"{audio.ChannelCount} ch{language}";
                case SubtitleStreamInfo subtitle:
                    return $"Subtitle #{subtitle.Index}: {subtitle.FormatName} " +
                           $"{subtitle.SubtitleType}{language}";
                default:
                    return $"#{stream.Index}: {stream.FormatName}{language}";
            }
        }
    }
}
