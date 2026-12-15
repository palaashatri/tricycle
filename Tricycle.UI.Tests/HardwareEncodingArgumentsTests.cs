using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;
using Tricycle.IO;
using Tricycle.Media.FFmpeg;
using Tricycle.Media.FFmpeg.Encoding;
using Tricycle.Media.FFmpeg.Models.Config;
using Tricycle.Media.FFmpeg.Serialization.Argument;
using Tricycle.Models;
using Tricycle.Models.Config;
using Tricycle.Models.Jobs;
using Tricycle.Models.Media;

namespace Tricycle.UI.Tests
{
    /// <summary>
    /// Checks that the hardware acceleration chosen in the UI reaches the generated
    /// ffmpeg arguments.
    /// </summary>
    [TestClass]
    public class HardwareEncodingArgumentsTests
    {
        const string ENCODERS =
            " V....D libx264              libx264 H.264 (codec h264)\n" +
            " V....D libx265              libx265 H.265 (codec hevc)\n" +
            " V....D h264_nvenc           NVIDIA NVENC H.264 encoder (codec h264)\n" +
            " V....D hevc_nvenc           NVIDIA NVENC HEVC encoder (codec hevc)\n";

        [TestMethod]
        public void UsesNvencInTheGeneratedArguments()
        {
            var transcoder = CreateTranscoder(EncoderSupport.Parse(ENCODERS));

            string arguments = transcoder.GetArguments(CreateJob(HardwareAcceleration.Nvenc, VideoFormat.Hevc));

            StringAssert.Contains(arguments, "hevc_nvenc");
            Assert.IsFalse(arguments.Contains("libx265"), arguments);
        }

        [TestMethod]
        public void UsesSoftwareWhenHardwareIsNotRequested()
        {
            var transcoder = CreateTranscoder(EncoderSupport.Parse(ENCODERS));

            string arguments = transcoder.GetArguments(CreateJob(HardwareAcceleration.None, VideoFormat.Hevc));

            StringAssert.Contains(arguments, "libx265");
            Assert.IsFalse(arguments.Contains("hevc_nvenc"), arguments);
        }

        [TestMethod]
        public void FallsBackToSoftwareWhenHardwareIsUnavailable()
        {
            var support = EncoderSupport.Parse(" V....D libx265  libx265 H.265 (codec hevc)\n");
            var transcoder = CreateTranscoder(support);

            string arguments = transcoder.GetArguments(CreateJob(HardwareAcceleration.Nvenc, VideoFormat.Hevc));

            StringAssert.Contains(arguments, "libx265");
        }

        [TestMethod]
        public void PrefersNvencForAuto()
        {
            var transcoder = CreateTranscoder(EncoderSupport.Parse(ENCODERS));

            string arguments = transcoder.GetArguments(CreateJob(HardwareAcceleration.Auto, VideoFormat.Hevc));

            StringAssert.Contains(arguments, "hevc_nvenc");
        }

        static TestableMediaTranscoder CreateTranscoder(EncoderSupport support)
        {
            return new TestableMediaTranscoder(new FFmpegConfig(), support);
        }

        static TranscodeJob CreateJob(HardwareAcceleration acceleration, VideoFormat format)
        {
            var videoStream = new VideoStreamInfo()
            {
                Index = 0,
                Dimensions = new Dimensions(1920, 1080),
                StorageDimensions = new Dimensions(1920, 1080)
            };

            return new TranscodeJob()
            {
                SourceInfo = new MediaInfo()
                {
                    FileName = "input.mkv",
                    Duration = TimeSpan.FromSeconds(10),
                    Streams = new StreamInfo[] { videoStream }
                },
                Format = ContainerFormat.Mkv,
                OutputFileName = "output.mkv",
                Streams = new List<OutputStream>()
                {
                    new VideoOutputStream()
                    {
                        SourceStreamIndex = 0,
                        Format = format,
                        Quality = 20,
                        HardwareAcceleration = acceleration
                    }
                }
            };
        }

        class TestableMediaTranscoder : MediaTranscoder
        {
            public TestableMediaTranscoder(FFmpegConfig config, EncoderSupport support)
                : base("ffmpeg.exe",
                       () => null,
                       CreateConfigManager(config),
                       new FFmpegArgumentGenerator(new ArgumentPropertyReflector()),
                       support)
            {
            }

            public string GetArguments(TranscodeJob job)
            {
                return GenerateArguments(job);
            }

            static IConfigManager<FFmpegConfig> CreateConfigManager(FFmpegConfig config)
            {
                var result = Substitute.For<IConfigManager<FFmpegConfig>>();
                result.Config.Returns(config);

                return result;
            }
        }
    }
}
