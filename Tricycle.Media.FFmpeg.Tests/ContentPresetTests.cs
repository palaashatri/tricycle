using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Tricycle.Models;
using Tricycle.Models.Media;
using Tricycle.Models.Presets;

namespace Tricycle.Media.FFmpeg.Tests
{
    [TestClass]
    public class ContentPresetTests
    {
        #region Helpers

        static MediaInfo CreateMedia(int width = 1920,
                                     int height = 1080,
                                     bool hdr = false,
                                     bool wideGamut = false,
                                     int audioTracks = 1,
                                     TimeSpan? duration = null)
        {
            var streams = new List<StreamInfo>()
            {
                new VideoStreamInfo()
                {
                    Index = 0,
                    Dimensions = new Dimensions(width, height),
                    StorageDimensions = new Dimensions(width, height),
                    DynamicRange = hdr ? DynamicRange.High : DynamicRange.Standard,
                    Color = new ColorInfo()
                    {
                        Primaries = hdr || wideGamut ? "bt2020" : "bt709",
                        Transfer = hdr ? "smpte2084" : "bt709",
                        Space = hdr || wideGamut ? "bt2020nc" : "bt709"
                    }
                }
            };

            for (int i = 0; i < audioTracks; i++)
            {
                streams.Add(new AudioStreamInfo() { Index = i + 1 });
            }

            return new MediaInfo()
            {
                FileName = "input.mkv",
                Duration = duration ?? TimeSpan.FromMinutes(10),
                Streams = streams
            };
        }

        #endregion

        #region Test Methods

        [TestMethod]
        public void BuiltInsContainTheExpectedPresets()
        {
            var presets = ContentPresetLibrary.Default.Presets;

            CollectionAssert.AreEquivalent(new[] { "Grainy Movie", "Cartoon Movie", "Documentary", "Concert" },
                                           presets.Select(p => p.Name).ToArray());
            Assert.AreEqual(presets.Count, presets.Select(p => p.Name).Distinct().Count());
        }

        [TestMethod]
        public void GrainyMovieUsesGrainPreservingOptions()
        {
            var preset = ContentPresetLibrary.Default.Presets.First(p => p.Name == "Grainy Movie");

            Assert.AreEqual("-1:-1", preset.EncoderOptions["deblock"]);
            Assert.AreEqual("400", preset.EncoderOptions["nr-intra"]);
            Assert.AreEqual("400", preset.EncoderOptions["nr-inter"]);
        }

        [TestMethod]
        public void CartoonMovieUsesAnimationOptions()
        {
            var preset = ContentPresetLibrary.Default.Presets.First(p => p.Name == "Cartoon Movie");

            Assert.AreEqual("6", preset.EncoderOptions["ref"]);
            Assert.AreEqual("16", preset.EncoderOptions["bframes"]);
            Assert.AreEqual("0.6", preset.EncoderOptions["aq-strength"]);
        }

        [TestMethod]
        public void DocumentaryUsesStableAllocationOptions()
        {
            var preset = ContentPresetLibrary.Default.Presets.First(p => p.Name == "Documentary");

            Assert.AreEqual("0.7", preset.EncoderOptions["qcomp"]);
            Assert.AreEqual("2", preset.EncoderOptions["frame-threads"]);
            Assert.AreEqual("48", preset.EncoderOptions["merange"]);
        }

        [TestMethod]
        public void ConcertCopiesAudio()
        {
            var preset = ContentPresetLibrary.Default.Presets.First(p => p.Name == "Concert");

            Assert.AreEqual(PresetAudioBehavior.Copy, preset.AudioBehavior);
        }

        [TestMethod]
        public void EmptyConditionsMatchAnyMediaWithVideo()
        {
            var conditions = new MatchConditions();

            Assert.IsTrue(conditions.Matches(CreateMedia()));
            Assert.IsTrue(conditions.Matches(CreateMedia(3840, 2160, hdr: true, audioTracks: 8)));
            Assert.IsFalse(conditions.Matches(new MediaInfo() { Streams = new List<StreamInfo>() }));
            Assert.AreEqual(0, conditions.Score());
        }

        [TestMethod]
        public void MatchesWithoutVideoStreamReturnsFalse()
        {
            var media = new MediaInfo()
            {
                Duration = TimeSpan.FromMinutes(10),
                Streams = new List<StreamInfo>() { new AudioStreamInfo() { Index = 0 } }
            };

            Assert.IsFalse(new MatchConditions().Matches(media));
        }

        [TestMethod]
        public void ResolutionConditionsAreInclusive()
        {
            var conditions = new MatchConditions() { MinWidth = 1280, MaxWidth = 1920, MinHeight = 720, MaxHeight = 1080 };

            Assert.IsTrue(conditions.Matches(CreateMedia(1280, 720)));
            Assert.IsTrue(conditions.Matches(CreateMedia(1920, 1080)));
            Assert.IsFalse(conditions.Matches(CreateMedia(1279, 720)));
            Assert.IsFalse(conditions.Matches(CreateMedia(1920, 1081)));
        }

        [TestMethod]
        public void HdrConditionMatchesDynamicRange()
        {
            Assert.IsTrue(new MatchConditions() { Hdr = true }.Matches(CreateMedia(hdr: true)));
            Assert.IsFalse(new MatchConditions() { Hdr = false }.Matches(CreateMedia(hdr: true)));
            Assert.IsTrue(new MatchConditions() { Hdr = false }.Matches(CreateMedia()));
        }

        [TestMethod]
        public void WideColorGamutConditionMatchesPrimaries()
        {
            Assert.IsTrue(new MatchConditions() { WideColorGamut = true }.Matches(CreateMedia(wideGamut: true)));
            Assert.IsFalse(new MatchConditions() { WideColorGamut = false }.Matches(CreateMedia(wideGamut: true)));
            Assert.IsTrue(new MatchConditions() { WideColorGamut = false }.Matches(CreateMedia()));
        }

        [TestMethod]
        public void AudioTrackCountConditionsAreInclusive()
        {
            var conditions = new MatchConditions() { MinAudioTrackCount = 2, MaxAudioTrackCount = 3 };

            Assert.IsFalse(conditions.Matches(CreateMedia(audioTracks: 1)));
            Assert.IsTrue(conditions.Matches(CreateMedia(audioTracks: 2)));
            Assert.IsTrue(conditions.Matches(CreateMedia(audioTracks: 3)));
            Assert.IsFalse(conditions.Matches(CreateMedia(audioTracks: 4)));
        }

        [TestMethod]
        public void DurationConditionsAreInclusive()
        {
            var conditions = new MatchConditions()
            {
                MinDuration = TimeSpan.FromMinutes(30),
                MaxDuration = TimeSpan.FromMinutes(60)
            };

            Assert.IsFalse(conditions.Matches(CreateMedia(duration: TimeSpan.FromMinutes(29))));
            Assert.IsTrue(conditions.Matches(CreateMedia(duration: TimeSpan.FromMinutes(30))));
            Assert.IsTrue(conditions.Matches(CreateMedia(duration: TimeSpan.FromMinutes(60))));
            Assert.IsFalse(conditions.Matches(CreateMedia(duration: TimeSpan.FromMinutes(61))));
        }

        [TestMethod]
        public void ScoreCountsConfiguredConditions()
        {
            var conditions = new MatchConditions()
            {
                MinHeight = 720,
                Hdr = true,
                MinDuration = TimeSpan.FromMinutes(1)
            };

            Assert.AreEqual(3, conditions.Score());
        }

        [TestMethod]
        public void DefaultLibraryRecommendsGrainyMovieForHdFilm()
        {
            var media = CreateMedia(1920, 1080, audioTracks: 1, duration: TimeSpan.FromMinutes(120));
            var preset = ContentPresetLibrary.Default.RecommendPreset(media);

            Assert.IsNotNull(preset);
            Assert.AreEqual("Grainy Movie", preset.Name);
        }

        [TestMethod]
        public void DefaultLibraryRecommendsCartoonMovieForSmallerAnimation()
        {
            var media = CreateMedia(1280, 720, audioTracks: 1, duration: TimeSpan.FromMinutes(90));
            var preset = ContentPresetLibrary.Default.RecommendPreset(media);

            Assert.IsNotNull(preset);
            Assert.AreEqual("Cartoon Movie", preset.Name);
        }

        [TestMethod]
        public void RecommendPresetPicksTheMostSpecificMatch()
        {
            var generic = new ContentPreset()
            {
                Name = "generic",
                MatchConditions = new MatchConditions()
            };
            var specific = new ContentPreset()
            {
                Name = "specific",
                MatchConditions = new MatchConditions() { MinHeight = 1080, Hdr = true }
            };
            var library = new ContentPresetLibrary(new[] { generic, specific });

            Assert.AreEqual("specific", library.RecommendPreset(CreateMedia(3840, 2160, hdr: true)).Name);
            Assert.AreEqual("generic", library.RecommendPreset(CreateMedia(640, 480)).Name);
        }

        [TestMethod]
        public void RecommendPresetKeepsTheFirstPresetOnATie()
        {
            var first = new ContentPreset()
            {
                Name = "first",
                MatchConditions = new MatchConditions() { MinHeight = 720 }
            };
            var second = new ContentPreset()
            {
                Name = "second",
                MatchConditions = new MatchConditions() { MinWidth = 1280 }
            };
            var library = new ContentPresetLibrary(new[] { first, second });

            Assert.AreEqual("first", library.RecommendPreset(CreateMedia()).Name);
        }

        [TestMethod]
        public void RecommendPresetReturnsNullWhenNothingMatches()
        {
            var preset = new ContentPreset()
            {
                Name = "hdr-only",
                MatchConditions = new MatchConditions() { Hdr = true }
            };
            var library = new ContentPresetLibrary(new[] { preset });

            Assert.IsNull(library.RecommendPreset(CreateMedia()));
            Assert.IsNull(library.RecommendPreset(new MediaInfo() { Streams = new List<StreamInfo>() }));
        }

        [TestMethod]
        public void RecommendPresetThrowsForNullMedia()
        {
            Assert.ThrowsException<ArgumentNullException>(() => ContentPresetLibrary.Default.RecommendPreset(null));
        }

        [TestMethod]
        public void PresetMatchesAndScoresThroughConditions()
        {
            var preset = new ContentPreset()
            {
                MatchConditions = new MatchConditions() { MinHeight = 720, MinAudioTrackCount = 1 }
            };

            Assert.IsTrue(preset.Matches(CreateMedia()));
            Assert.AreEqual(2, preset.Score(CreateMedia()));
            Assert.AreEqual(0, preset.Score(CreateMedia(height: 480)));
        }

        #endregion
    }
}
