using System.Collections.Generic;

namespace Tricycle.Cli.Commands
{
    /// <summary>
    /// A serialization-friendly summary of a <see cref="Tricycle.Models.Media.MediaInfo"/>.
    /// </summary>
    public sealed class ProbeResult
    {
        public string FileName { get; set; }

        public string FormatName { get; set; }

        public string Duration { get; set; }

        public IList<ProbeStreamResult> Streams { get; set; } = new List<ProbeStreamResult>();
    }

    /// <summary>
    /// A serialization-friendly summary of a <see cref="Tricycle.Models.Media.StreamInfo"/>.
    /// </summary>
    public sealed class ProbeStreamResult
    {
        public int Index { get; set; }

        public string Type { get; set; }

        public string Codec { get; set; }

        public string Language { get; set; }

        public int? Width { get; set; }

        public int? Height { get; set; }

        public int? BitDepth { get; set; }

        public string DynamicRange { get; set; }

        public int? Channels { get; set; }

        public string AudioFormat { get; set; }

        public string SubtitleType { get; set; }

        public string SubtitleFormat { get; set; }
    }
}
