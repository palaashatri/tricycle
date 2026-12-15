using System.Collections.Generic;
using Tricycle.Models.Media;

namespace Tricycle.Models.Presets
{
    /// <summary>
    /// A named set of encoding preferences that can be recommended for a piece of media
    /// based on <see cref="MatchConditions"/>.
    /// </summary>
    public class ContentPreset
    {
        /// <summary>Gets or sets the unique, human readable name of the preset.</summary>
        public string Name { get; set; }

        /// <summary>Gets or sets a description of the kind of content the preset targets.</summary>
        public string Description { get; set; }

        /// <summary>Gets or sets the conditions that decide whether this preset fits a source.</summary>
        public MatchConditions MatchConditions { get; set; } = new MatchConditions();

        /// <summary>
        /// Gets or sets extra encoder options (x265 parameter names and values) that
        /// fine-tune the encode for this kind of content.
        /// </summary>
        public IDictionary<string, string> EncoderOptions { get; set; } = new Dictionary<string, string>();

        /// <summary>Gets or sets what the preset does with audio tracks.</summary>
        public PresetAudioBehavior AudioBehavior { get; set; }

        /// <summary>Whether this preset applies to <paramref name="media"/>.</summary>
        public bool Matches(MediaInfo media)
        {
            return MatchConditions != null && MatchConditions.Matches(media);
        }

        /// <summary>
        /// How good a match this preset is for <paramref name="media"/> (0 when it does
        /// not apply).
        /// </summary>
        public int Score(MediaInfo media)
        {
            return Matches(media) ? MatchConditions.Score() : 0;
        }

        /// <summary>Returns the preset name for display.</summary>
        public override string ToString()
        {
            return Name ?? base.ToString();
        }
    }
}
