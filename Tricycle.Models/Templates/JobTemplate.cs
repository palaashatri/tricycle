using System;
using System.Collections.Generic;

namespace Tricycle.Models.Templates
{
    public class JobTemplate
    {
        public ContainerFormat Format { get; set; }
        public TimeSpan? StartTime { get; set; }
        public TimeSpan? EndTime { get; set; }
        public IDictionary<string, string> Tags { get; set; }
        public VideoTemplate Video { get; set; }
        public SubtitleTemplate Subtitles { get; set; }
        public IList<AudioTemplate> AudioTracks { get; set; }
    }
}
