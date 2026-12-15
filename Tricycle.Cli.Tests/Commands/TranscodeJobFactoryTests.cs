using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Tricycle.Cli.Commands;
using Tricycle.Models;
using Tricycle.Models.Jobs;

namespace Tricycle.Cli.Tests.Commands
{
    [TestClass]
    public class TranscodeJobFactoryTests
    {
        TranscodeJobFactory _factory;

        [TestInitialize]
        public void Setup()
        {
            _factory = new TranscodeJobFactory();
        }

        static TranscodeOptions CreateOptions(string output = "output.mp4")
        {
            return new TranscodeOptions()
            {
                Source = "input.mkv",
                Output = output
            };
        }

        [TestMethod]
        public void CreatesVideoOutputStreamFromPrimaryVideo()
        {
            var job = _factory.Create(TestMedia.Create(), CreateOptions());

            var video = job.Streams.OfType<VideoOutputStream>().Single();

            Assert.AreEqual(0, video.SourceStreamIndex);
            Assert.AreEqual(VideoFormat.Avc, video.Format);
            Assert.AreEqual(TranscodeOptions.DefaultQuality, video.Quality);
        }

        [TestMethod]
        public void CreatesAudioOutputStreamForEachAudioStream()
        {
            var job = _factory.Create(TestMedia.Create(), CreateOptions());

            // video + one audio (the subtitle stream is not mapped)
            Assert.AreEqual(2, job.Streams.Count);

            var audio = job.Streams.OfType<AudioOutputStream>().Single();

            Assert.AreEqual(1, audio.SourceStreamIndex);
            Assert.AreEqual(AudioFormat.Aac, audio.Format);
            Assert.AreEqual(AudioMixdown.Stereo, audio.Mixdown);
            Assert.AreEqual(TranscodeOptions.DefaultAudioQuality, audio.Quality);
        }

        [TestMethod]
        public void AudioCopyCreatesPassthroughStreams()
        {
            var options = CreateOptions();
            options.AudioCopy = true;

            var job = _factory.Create(TestMedia.Create(), options);

            Assert.AreEqual(2, job.Streams.Count);
            Assert.IsFalse(job.Streams[1] is AudioOutputStream);
            Assert.AreEqual(1, job.Streams[1].SourceStreamIndex);
        }

        [TestMethod]
        public void MapsH265ToHevc()
        {
            var options = CreateOptions();
            options.Codec = VideoFormat.Hevc;

            var job = _factory.Create(TestMedia.Create(), options);

            Assert.AreEqual(VideoFormat.Hevc, job.Streams.OfType<VideoOutputStream>().Single().Format);
        }

        [TestMethod]
        public void CopiesBitrateToMaxBitrate()
        {
            var options = CreateOptions();
            options.Bitrate = 5000;

            var job = _factory.Create(TestMedia.Create(), options);

            Assert.AreEqual(5000, job.Streams.OfType<VideoOutputStream>().Single().MaxBitrate);
        }

        [TestMethod]
        public void CopiesMetadata()
        {
            var options = CreateOptions();
            options.Metadata["title"] = "Hello";

            var job = _factory.Create(TestMedia.Create(), options);

            Assert.AreEqual("Hello", job.Metadata["title"]);
        }

        [TestMethod]
        public void LeavesMetadataNullWhenNoTagsAreGiven()
        {
            var job = _factory.Create(TestMedia.Create(), CreateOptions());

            Assert.IsNull(job.Metadata);
        }

        [TestMethod]
        public void CopiesTrimTimes()
        {
            var options = CreateOptions();
            options.StartTime = TimeSpan.FromSeconds(10);
            options.EndTime = TimeSpan.FromSeconds(70);

            var job = _factory.Create(TestMedia.Create(), options);

            Assert.AreEqual(TimeSpan.FromSeconds(10), job.StartTime);
            Assert.AreEqual(TimeSpan.FromSeconds(70), job.EndTime);
        }

        [TestMethod]
        [DataRow("output.mp4", ContainerFormat.Mp4)]
        [DataRow("output.m4v", ContainerFormat.Mp4)]
        [DataRow("output.mkv", ContainerFormat.Mkv)]
        [DataRow("OUTPUT.MKV", ContainerFormat.Mkv)]
        public void MapsOutputExtensionToContainer(string fileName, ContainerFormat expected)
        {
            Assert.AreEqual(expected, TranscodeJobFactory.GetContainerFormat(fileName));
        }

        [TestMethod]
        public void ThrowsForUnsupportedExtension()
        {
            var ex = Assert.ThrowsException<CliException>(
                () => _factory.Create(TestMedia.Create(), CreateOptions("output.avi")));

            StringAssert.Contains(ex.Message, "unsupported output file extension '.avi'");
        }

        [TestMethod]
        public void ThrowsWhenMediaHasNoVideoStream()
        {
            var ex = Assert.ThrowsException<CliException>(
                () => _factory.Create(TestMedia.CreateAudioOnly(), CreateOptions()));

            StringAssert.Contains(ex.Message, "does not contain a video stream");
        }

        [TestMethod]
        public void ThrowsWhenEndIsNotAfterStart()
        {
            var options = CreateOptions();
            options.StartTime = TimeSpan.FromSeconds(30);
            options.EndTime = TimeSpan.FromSeconds(30);

            var ex = Assert.ThrowsException<CliException>(() => _factory.Create(TestMedia.Create(), options));

            StringAssert.Contains(ex.Message, "--end must be greater than --start");
        }
    }
}
