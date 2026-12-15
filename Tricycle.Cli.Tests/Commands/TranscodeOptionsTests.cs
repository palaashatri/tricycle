using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Tricycle.Cli.Commands;
using Tricycle.Cli.Parsing;
using Tricycle.Models;

namespace Tricycle.Cli.Tests.Commands
{
    [TestClass]
    public class TranscodeOptionsTests
    {
        static TranscodeOptions Parse(params string[] args)
        {
            ParseResult result = ArgumentParser.Parse(CliDefinition.Create(), args);

            return TranscodeOptions.FromCommand(result.Command);
        }

        [TestMethod]
        public void ReadsEveryOption()
        {
            var options = Parse("plan",
                                "input.mkv",
                                "--output", "out.mp4",
                                "--codec", "h265",
                                "--quality", "18",
                                "--bitrate", "5000",
                                "--start", "00:00:10",
                                "--end", "00:01:00",
                                "--tag", "title=Hello",
                                "--tag", "artist=Me",
                                "--audio-copy");

            Assert.AreEqual("input.mkv", options.Source);
            Assert.AreEqual("out.mp4", options.Output);
            Assert.AreEqual(VideoFormat.Hevc, options.Codec);
            Assert.AreEqual(18m, options.Quality);
            Assert.AreEqual(5000, options.Bitrate);
            Assert.AreEqual(TimeSpan.FromSeconds(10), options.StartTime);
            Assert.AreEqual(TimeSpan.FromSeconds(60), options.EndTime);
            Assert.AreEqual("Hello", options.Metadata["title"]);
            Assert.AreEqual("Me", options.Metadata["artist"]);
            Assert.IsTrue(options.AudioCopy);
        }

        [TestMethod]
        public void AppliesDefaults()
        {
            var options = Parse("plan", "input.mkv", "--output", "out.mp4");

            Assert.AreEqual(VideoFormat.Avc, options.Codec);
            Assert.AreEqual(TranscodeOptions.DefaultQuality, options.Quality);
            Assert.IsNull(options.Bitrate);
            Assert.IsNull(options.StartTime);
            Assert.IsNull(options.EndTime);
            Assert.AreEqual(0, options.Metadata.Count);
            Assert.IsFalse(options.AudioCopy);
        }

        [TestMethod]
        public void RejectsQualityAboveRange()
        {
            var ex = Assert.ThrowsException<CliException>(
                () => Parse("plan", "input.mkv", "--output", "out.mp4", "--quality", "60"));

            StringAssert.Contains(ex.Message, "between 0 and 51");
        }

        [TestMethod]
        public void RejectsNonNumericQuality()
        {
            var ex = Assert.ThrowsException<CliException>(
                () => Parse("plan", "input.mkv", "--output", "out.mp4", "--quality", "abc"));

            StringAssert.Contains(ex.Message, "invalid value 'abc' for option '--quality'");
        }

        [TestMethod]
        public void RejectsNonPositiveBitrate()
        {
            var ex = Assert.ThrowsException<CliException>(
                () => Parse("plan", "input.mkv", "--output", "out.mp4", "--bitrate", "0"));

            StringAssert.Contains(ex.Message, "expected a positive integer");
        }

        [TestMethod]
        public void RejectsInvalidStartTime()
        {
            var ex = Assert.ThrowsException<CliException>(
                () => Parse("plan", "input.mkv", "--output", "out.mp4", "--start", "nope"));

            StringAssert.Contains(ex.Message, "invalid value 'nope' for option '--start'");
        }

        [TestMethod]
        public void RejectsTagWithoutValue()
        {
            var ex = Assert.ThrowsException<CliException>(
                () => Parse("plan", "input.mkv", "--output", "out.mp4", "--tag", "title"));

            StringAssert.Contains(ex.Message, "expected key=value");
        }

        [TestMethod]
        public void RejectsEndBeforeStart()
        {
            var ex = Assert.ThrowsException<CliException>(
                () => Parse("plan",
                            "input.mkv",
                            "--output", "out.mp4",
                            "--start", "00:02:00",
                            "--end", "00:01:00"));

            StringAssert.Contains(ex.Message, "--end must be greater than --start");
        }

        [TestMethod]
        public void AllowsStartWithoutEnd()
        {
            var options = Parse("plan", "input.mkv", "--output", "out.mp4", "--start", "10");

            Assert.AreEqual(TimeSpan.FromSeconds(10), options.StartTime);
            Assert.IsNull(options.EndTime);
        }
    }
}
