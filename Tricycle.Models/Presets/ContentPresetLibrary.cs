using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Tricycle.Models.Media;

namespace Tricycle.Models.Presets
{
    /// <summary>
    /// A collection of <see cref="ContentPreset"/> instances that can recommend the best
    /// preset for a piece of media.
    /// </summary>
    public class ContentPresetLibrary
    {
        /// <summary>
        /// Gets the library containing the built-in presets: Grainy Movie, Cartoon Movie,
        /// Documentary and Concert.
        /// </summary>
        public static ContentPresetLibrary Default { get; } = new ContentPresetLibrary(CreateBuiltIns());

        /// <summary>
        /// Gets the presets in recommendation order. For the built-in library the
        /// match conditions are heuristics: content type cannot be read from stream
        /// metadata, so a user can always pick a preset manually.
        /// </summary>
        public IReadOnlyList<ContentPreset> Presets { get; }

        /// <summary>
        /// Creates a library from <paramref name="presets"/>.
        /// </summary>
        public ContentPresetLibrary(IEnumerable<ContentPreset> presets)
        {
            if (presets == null)
            {
                throw new ArgumentNullException(nameof(presets));
            }

            Presets = new ReadOnlyCollection<ContentPreset>(presets.Where(p => p != null).ToList());
        }

        /// <summary>
        /// Picks the preset that best matches <paramref name="media"/>.
        /// "Best" means the matching preset with the most specific conditions; the first
        /// preset wins ties so the result is deterministic.
        /// </summary>
        /// <param name="media">The media to recommend a preset for.</param>
        /// <returns>The best matching preset, or null when no preset matches.</returns>
        public ContentPreset RecommendPreset(MediaInfo media)
        {
            if (media == null)
            {
                throw new ArgumentNullException(nameof(media));
            }

            ContentPreset best = null;
            int bestScore = -1;

            foreach (var preset in Presets)
            {
                if (!preset.Matches(media))
                {
                    continue;
                }

                int score = preset.MatchConditions.Score();

                if (score > bestScore)
                {
                    best = preset;
                    bestScore = score;
                }
            }

            return best;
        }

        static IEnumerable<ContentPreset> CreateBuiltIns()
        {
            // Content type cannot be read from stream metadata, so the conditions are
            // documented heuristics. The user can always pick a preset manually.
            yield return new ContentPreset()
            {
                Name = "Grainy Movie",
                Description = "Live-action film with visible grain: preserves detail and avoids smearing noise.",
                MatchConditions = new MatchConditions()
                {
                    MinHeight = 1080,
                    MinDuration = TimeSpan.FromMinutes(60),
                    Hdr = false
                },
                EncoderOptions = new Dictionary<string, string>()
                {
                    { "deblock", "-1:-1" },
                    { "nr-intra", "400" },
                    { "nr-inter", "400" }
                }
            };

            yield return new ContentPreset()
            {
                Name = "Cartoon Movie",
                Description = "Animation with flat colours and sharp edges: spends bits on clean lines and gradients.",
                MatchConditions = new MatchConditions()
                {
                    MinHeight = 720,
                    MaxDuration = TimeSpan.FromMinutes(105),
                    Hdr = false
                },
                EncoderOptions = new Dictionary<string, string>()
                {
                    { "ref", "6" },
                    { "bframes", "16" },
                    { "aq-strength", "0.6" }
                }
            };

            yield return new ContentPreset()
            {
                Name = "Documentary",
                Description = "Talking heads and archive footage: a stable, evenly allocated bitrate.",
                MatchConditions = new MatchConditions()
                {
                    MinAudioTrackCount = 2,
                    MaxDuration = TimeSpan.FromMinutes(90)
                },
                EncoderOptions = new Dictionary<string, string>()
                {
                    { "qcomp", "0.7" },
                    { "frame-threads", "2" },
                    { "merange", "48" }
                }
            };

            yield return new ContentPreset()
            {
                Name = "Concert",
                Description = "Live music: the audio mix is the point, so audio tracks are copied untouched.",
                MatchConditions = new MatchConditions()
                {
                    MinAudioTrackCount = 3,
                    MinDuration = TimeSpan.FromMinutes(60)
                },
                EncoderOptions = new Dictionary<string, string>(),
                AudioBehavior = PresetAudioBehavior.Copy
            };
        }
    }
}
