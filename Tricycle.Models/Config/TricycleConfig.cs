using System;
using System.Collections.Generic;
using System.Linq;

namespace Tricycle.Models.Config
{
    public class TricycleConfig
    {
        public Version Version { get; set; }
        public VideoConfig Video { get; set; }
        public AudioConfig Audio { get; set; }
        public bool ForcedSubtitlesOnly { get; set; }
        public bool PreferSoftSubtitles { get; set; }
        public IDictionary<ContainerFormat, string> DefaultFileExtensions { get; set; }
        public bool CompletionAlert { get; set; }
        public bool DeleteIncompleteFiles { get; set; }
        public AutomationMode DestinationDirectoryMode { get; set; }
        public string DestinationDirectory { get; set; }
        public bool Trace { get; set; }

        /// <summary>
        /// Gets or sets the UI language as an ISO 639-1 code (for example "en" or "fr").
        /// A null or empty value means the language is detected from the OS UI culture.
        /// </summary>
        public string Language { get; set; }

        public TricycleConfig Clone()
        {
            return new TricycleConfig()
            {
                Version = Version,
                Video = Video?.Clone(),
                Audio = Audio?.Clone(),
                ForcedSubtitlesOnly = ForcedSubtitlesOnly,
                PreferSoftSubtitles = PreferSoftSubtitles,
                DefaultFileExtensions = DefaultFileExtensions?.ToDictionary(p => p.Key, p => p.Value),
                CompletionAlert = CompletionAlert,
                DeleteIncompleteFiles = DeleteIncompleteFiles,
                DestinationDirectoryMode = DestinationDirectoryMode,
                DestinationDirectory = DestinationDirectory,
                Trace = Trace,
                Language = Language
            };
        }
    }
}
