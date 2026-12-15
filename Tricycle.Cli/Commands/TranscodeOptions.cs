using System;
using System.Collections.Generic;
using System.Globalization;
using Tricycle.Cli.Parsing;
using Tricycle.Models;

namespace Tricycle.Cli.Commands
{
    /// <summary>
    /// The transcode settings shared by the <c>plan</c>, <c>convert</c> and <c>queue add</c>
    /// commands. This is also what the queue persists for each job.
    /// </summary>
    public sealed class TranscodeOptions
    {
        public const decimal DefaultQuality = 20;
        public const decimal DefaultAudioQuality = 160;

        public string Source { get; set; }

        public string Output { get; set; }

        public VideoFormat Codec { get; set; } = VideoFormat.Avc;

        public decimal Quality { get; set; } = DefaultQuality;

        public int? Bitrate { get; set; }

        public TimeSpan? StartTime { get; set; }

        public TimeSpan? EndTime { get; set; }

        public Dictionary<string, string> Metadata { get; set; } = new Dictionary<string, string>();

        public bool AudioCopy { get; set; }

        /// <summary>
        /// Reads the transcode options from a parsed command.
        /// </summary>
        /// <exception cref="CliException">A value is invalid.</exception>
        public static TranscodeOptions FromCommand(ParsedCommand command)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            var result = new TranscodeOptions()
            {
                Source = command.GetArgument(0),
                Output = command.GetOption("--output"),
                Codec = ParseCodec(command.GetOption("--codec")),
                Quality = ParseQuality(command.GetOption("--quality")),
                Bitrate = ParseBitrate(command.GetOption("--bitrate")),
                StartTime = ParseTime(command.GetOption("--start"), "--start"),
                EndTime = ParseTime(command.GetOption("--end"), "--end"),
                AudioCopy = command.HasOption("--audio-copy")
            };

            foreach (string tag in command.GetOptionValues("--tag"))
            {
                int index = tag.IndexOf('=');

                if (index <= 0)
                {
                    throw new CliException(
                        $"invalid value '{tag}' for option '--tag' (expected key=value)");
                }

                string key = tag.Substring(0, index);
                string value = tag.Substring(index + 1);

                result.Metadata[key] = value;
            }

            if (string.IsNullOrWhiteSpace(result.Source))
            {
                throw new CliException("missing required argument '<source>'");
            }

            if (string.IsNullOrWhiteSpace(result.Output))
            {
                throw new CliException("missing required option '--output'");
            }

            if (result.StartTime.HasValue &&
                result.EndTime.HasValue &&
                result.EndTime.Value <= result.StartTime.Value)
            {
                throw new CliException("--end must be greater than --start");
            }

            return result;
        }

        static VideoFormat ParseCodec(string value)
        {
            switch (value)
            {
                case null:
                case "h264":
                    return VideoFormat.Avc;
                case "h265":
                    return VideoFormat.Hevc;
                default:
                    throw new CliException(
                        $"invalid value '{value}' for option '--codec' (expected one of: h264, h265)");
            }
        }

        static decimal ParseQuality(string value)
        {
            if (value == null)
            {
                return DefaultQuality;
            }

            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int quality) ||
                quality < 0 ||
                quality > 51)
            {
                throw new CliException(
                    $"invalid value '{value}' for option '--quality' (expected an integer between 0 and 51)");
            }

            return quality;
        }

        static int? ParseBitrate(string value)
        {
            if (value == null)
            {
                return null;
            }

            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int bitrate) ||
                bitrate <= 0)
            {
                throw new CliException(
                    $"invalid value '{value}' for option '--bitrate' (expected a positive integer)");
            }

            return bitrate;
        }

        static TimeSpan? ParseTime(string value, string optionName)
        {
            if (value == null)
            {
                return null;
            }

            if (!TimeCode.TryParse(value, out TimeSpan result))
            {
                throw new CliException(
                    $"invalid value '{value}' for option '{optionName}' " +
                    "(expected HH:MM:SS, MM:SS or seconds)");
            }

            return result;
        }
    }
}
