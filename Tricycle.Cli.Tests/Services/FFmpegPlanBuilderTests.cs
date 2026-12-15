using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Tricycle.Cli.Commands;
using Tricycle.Cli.Services;
using Tricycle.Media.FFmpeg;
using Tricycle.Media.FFmpeg.Models.Config;
using Tricycle.Media.FFmpeg.Serialization.Argument;
using Tricycle.Models.Media;

namespace Tricycle.Cli.Tests.Services
{
    [TestClass]
    public class FFmpegPlanBuilderTests
    {
        FFmpegPlanBuilder _builder;
        TranscodeJobFactory _factory;

        [TestInitialize]
        public void Setup()
        {
            var configManager = new InMemoryConfigManager<FFmpegConfig>(DefaultFFmpegConfig.Create());

            _builder = new FFmpegPlanBuilder(configManager,
                                            new FFmpegArgumentGenerator(new ArgumentPropertyReflector()));
            _factory = new TranscodeJobFactory();
        }

        string Plan(Action<TranscodeOptions> configure = null, MediaInfo media = null)
        {
            var options = new TranscodeOptions()
            {
                Source = "input.mkv",
                Output = "output.mp4"
            };

            configure?.Invoke(options);

            return _builder.BuildArguments(_factory.Create(media ?? TestMedia.Create(), options));
        }

        [TestMethod]
        public void IncludesInputAndOutput()
        {
            string arguments = Plan();

            StringAssert.Contains(arguments, "-hide_banner");
            StringAssert.Contains(arguments, "-y");
            StringAssert.Contains(arguments, "-i \"input.mkv\"");
            StringAssert.Contains(arguments, "-f mp4");
            StringAssert.Contains(arguments, "output.mp4");
        }

        [TestMethod]
        public void MapsVideoAndAudioStreams()
        {
            string arguments = Plan();

            StringAssert.Contains(arguments, "-map 0:0");
            StringAssert.Contains(arguments, "-map 0:1");
        }

        [TestMethod]
        public void UsesLibx264WithPresetAndCrf()
        {
            string arguments = Plan();

            StringAssert.Contains(arguments, "-c:v:0 libx264");
            StringAssert.Contains(arguments, "-preset medium");
            StringAssert.Contains(arguments, "-crf 20");
        }

        [TestMethod]
        public void UsesLibx265ForHevc()
        {
            string arguments = Plan(o => o.Codec = Tricycle.Models.VideoFormat.Hevc);

            StringAssert.Contains(arguments, "-c:v:0 libx265");
        }

        [TestMethod]
        public void AppliesBitrateLimit()
        {
            string arguments = Plan(o => o.Bitrate = 5000);

            StringAssert.Contains(arguments, "-maxrate 5000k");
            StringAssert.Contains(arguments, "-bufsize 10000k");
        }

        [TestMethod]
        public void AudioCopyUsesCopyCodec()
        {
            string arguments = Plan(o => o.AudioCopy = true);

            StringAssert.Contains(arguments, "-c:a:0 copy");
        }

        [TestMethod]
        public void AppliesMetadataTags()
        {
            string arguments = Plan(o => o.Metadata["title"] = "Hello");

            StringAssert.Contains(arguments, "-metadata:g title=\"Hello\"");
        }

        [TestMethod]
        public void PlacesStartBeforeInputAndDurationAfter()
        {
            string arguments = Plan(o =>
            {
                o.StartTime = TimeSpan.FromSeconds(10);
                o.EndTime = TimeSpan.FromSeconds(60);
            });

            int startIndex = arguments.IndexOf("-ss", StringComparison.Ordinal);
            int inputIndex = arguments.IndexOf("-i", StringComparison.Ordinal);

            Assert.IsTrue(startIndex >= 0, "The start time was not included.");
            Assert.IsTrue(startIndex < inputIndex, "The start time was not before the input.");
            StringAssert.Contains(arguments, "-t 00:50");
        }

        [TestMethod]
        public void UsesEndTimeWhenOnlyEndIsGiven()
        {
            string arguments = Plan(o => o.EndTime = TimeSpan.FromSeconds(60));

            StringAssert.Contains(arguments, "-to 01:00");
        }

        [TestMethod]
        public void UsesMatroskaMuxerForMkv()
        {
            string arguments = Plan(o => o.Output = "output.mkv");

            StringAssert.Contains(arguments, "-f matroska");
        }
    }
}
