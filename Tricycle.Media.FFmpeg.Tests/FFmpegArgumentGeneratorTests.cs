using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;
using Tricycle.Media.FFmpeg.Models.Jobs;
using Tricycle.Media.FFmpeg.Serialization.Argument;
using Tricycle.Models;

namespace Tricycle.Media.FFmpeg.Tests
{
    [TestClass]
    public class FFmpegArgumentGeneratorTests
    {
        #region Fields

        FFmpegArgumentGenerator _generator;
        IArgumentPropertyReflector _reflector;
        IArgumentConverter _mockConverter;

        #endregion

        #region Test Setup

        [TestInitialize]
        public void Setup()
        {
            _reflector = Substitute.For<IArgumentPropertyReflector>();
            _generator = new FFmpegArgumentGenerator(_reflector);
            _mockConverter = Substitute.For<IArgumentConverter>();

            _mockConverter.Convert(Arg.Any<string>(), Arg.Any<object>()).Returns(x => $"{x[0]} {x[1]}");
        }

        #endregion

        #region Test Methods

        [TestMethod]
        [ExpectedException(typeof(ArgumentNullException))]
        public void GenerateArgumentsThrowsForNullArgument()
        {
            _generator.GenerateArguments(null);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void GenerateArgumentsThrowsForEmptyInputFileName()
        {
            var job = new FFmpegJob();

            _generator.GenerateArguments(job);
        }

        [TestMethod]
        public void GenerateArgumentsCallsReflector()
        {
            var job = new FFmpegJob()
            {
                InputFileName = "test"
            };

            _generator.GenerateArguments(job);

            _reflector.Received().Reflect(job);
        }

        [TestMethod]
        public void GenerateArgumentsUsesArgumentName()
        {
            var job = new FFmpegJob()
            {
                InputFileName = "test"
            };

            _reflector.Reflect(job).Returns(new ArgumentProperty[]
            {
                new ArgumentProperty()
                {
                    ArgumentName = "-f",
                    Converter = _mockConverter
                }
            });

            string actual = _generator.GenerateArguments(job);

            Assert.IsNotNull(actual);
            Assert.IsTrue(actual.Contains("-f"), "The result did not contain the argument name.");
        }

        [TestMethod]
        public void GenerateArgumentsUsesArgumentConverter()
        {
            var job = new FFmpegJob()
            {
                InputFileName = "/Users/fred/Movies/movie.mkv"
            };

            _reflector.Reflect(job).Returns(new ArgumentProperty[]
            {
                new ArgumentProperty()
                {
                    Value = job.InputFileName,
                    Converter = _mockConverter
                }
            });

            string actual = _generator.GenerateArguments(job);

            Assert.IsNotNull(actual);
            Assert.IsTrue(actual.Contains(job.InputFileName), "The result did not contain the converted value.");
        }

        [TestMethod]
        public void GenerateArgumentsUsesPlaceholderForMissingOutput()
        {
            var job = new FFmpegJob()
            {
                InputFileName = "test"
            };
            string actual = _generator.GenerateArguments(job);

            Assert.IsNotNull(actual);
            Assert.IsTrue(actual.EndsWith($"-f null -", StringComparison.InvariantCulture),
                          "The result did not end with the output placeholder.");
        }

        [TestMethod]
        public void GenerateArgumentsIncludesBitrateLimitForVideoCodec()
        {
            var generator = new FFmpegArgumentGenerator(new ArgumentPropertyReflector());
            var job = new FFmpegJob()
            {
                InputFileName = "source.mkv",
                OutputFileName = "destination.mp4",
                Streams = new MappedStream[]
                {
                    new MappedVideoStream(new StreamInput(0, 0))
                    {
                        Codec = new X26xCodec("libx264")
                        {
                            Crf = 20,
                            MaxBitrate = "5000k",
                            BufferSize = "10000k"
                        }
                    }
                }
            };

            string actual = generator.GenerateArguments(job);

            StringAssert.Contains(actual, "-maxrate 5000k");
            StringAssert.Contains(actual, "-bufsize 10000k");
        }

        [TestMethod]
        public void GenerateArgumentsDelimitsArguments()
        {
            var job = new FFmpegJob()
            {
                InputFileName = "/Users/fred/Movies/source.mkv",
                OutputFileName = "/Users/fred/Movies/destination.m4v",
                Format = "mp4"
            };

            _reflector.Reflect(job).Returns(new ArgumentProperty[]
            {
                new ArgumentProperty()
                {
                    ArgumentName = "-i",
                    Value = job.InputFileName,
                    Converter = _mockConverter
                },
                new ArgumentProperty()
                {
                    ArgumentName = "-f",
                    Value = job.Format,
                    Converter = _mockConverter
                },
                new ArgumentProperty()
                {
                    ArgumentName = "-o",
                    Value = job.OutputFileName,
                    Converter = _mockConverter
                }
            });

            string expected = $"-i {job.InputFileName} -f {job.Format} -o {job.OutputFileName}";
            string actual = _generator.GenerateArguments(job);

            Assert.AreEqual(expected, actual);
        }

        [TestMethod]
        public void GenerateArgumentsPutsStartTimeBeforeInput()
        {
            var generator = new FFmpegArgumentGenerator(new ArgumentPropertyReflector());
            var job = new FFmpegJob()
            {
                InputFileName = "source.mkv",
                OutputFileName = "destination.mp4",
                StartTime = new TimeSpan(0, 0, 10)
            };

            string actual = generator.GenerateArguments(job);

            StringAssert.Contains(actual, "-ss 00:10");
            Assert.IsTrue(actual.IndexOf("-ss", StringComparison.Ordinal) <
                          actual.IndexOf("-i", StringComparison.Ordinal),
                          "The start time was not before the input.");
        }

        [TestMethod]
        public void GenerateArgumentsIncludesEndTime()
        {
            var generator = new FFmpegArgumentGenerator(new ArgumentPropertyReflector());
            var job = new FFmpegJob()
            {
                InputFileName = "source.mkv",
                OutputFileName = "destination.mp4",
                EndTime = new TimeSpan(0, 1, 30)
            };

            string actual = generator.GenerateArguments(job);

            StringAssert.Contains(actual, "-to 01:30");
            Assert.IsTrue(actual.IndexOf("-to", StringComparison.Ordinal) >
                          actual.IndexOf("-i", StringComparison.Ordinal),
                          "The end time was not after the input.");
        }

        [TestMethod]
        public void GenerateArgumentsIncludesDuration()
        {
            var generator = new FFmpegArgumentGenerator(new ArgumentPropertyReflector());
            var job = new FFmpegJob()
            {
                InputFileName = "source.mkv",
                OutputFileName = "destination.mp4",
                StartTime = new TimeSpan(0, 0, 10),
                Duration = new TimeSpan(0, 0, 20)
            };

            string actual = generator.GenerateArguments(job);

            StringAssert.Contains(actual, "-t 00:20");
        }

        [TestMethod]
        public void GenerateArgumentsIncludesNvencQualityOptions()
        {
            var generator = new FFmpegArgumentGenerator(new ArgumentPropertyReflector());
            var job = new FFmpegJob()
            {
                InputFileName = "source.mkv",
                OutputFileName = "destination.mkv",
                Streams = new MappedStream[]
                {
                    new MappedVideoStream(new StreamInput(0, 0))
                    {
                        Codec = new NvencCodec("hevc_nvenc")
                        {
                            Preset = "p5",
                            RateControl = "vbr",
                            ConstantQuality = 20,
                            Bitrate = "0"
                        }
                    }
                }
            };

            string actual = generator.GenerateArguments(job);

            StringAssert.Contains(actual, "-c:v:0 hevc_nvenc");
            StringAssert.Contains(actual, "-preset p5");
            StringAssert.Contains(actual, "-rc vbr");
            StringAssert.Contains(actual, "-cq 20");
            StringAssert.Contains(actual, "-b:v 0");
        }

        [TestMethod]
        public void GenerateArgumentsIncludesQsvQualityOptions()
        {
            var generator = new FFmpegArgumentGenerator(new ArgumentPropertyReflector());
            var job = new FFmpegJob()
            {
                InputFileName = "source.mkv",
                OutputFileName = "destination.mkv",
                Streams = new MappedStream[]
                {
                    new MappedVideoStream(new StreamInput(0, 0))
                    {
                        Codec = new QsvCodec("h264_qsv")
                        {
                            Preset = "fast",
                            GlobalQuality = 22
                        }
                    }
                }
            };

            string actual = generator.GenerateArguments(job);

            StringAssert.Contains(actual, "-c:v:0 h264_qsv");
            StringAssert.Contains(actual, "-preset fast");
            StringAssert.Contains(actual, "-global_quality 22");
        }

        [TestMethod]
        public void GenerateArgumentsIncludesVideoToolboxQualityOptions()
        {
            var generator = new FFmpegArgumentGenerator(new ArgumentPropertyReflector());
            var job = new FFmpegJob()
            {
                InputFileName = "source.mkv",
                OutputFileName = "destination.mkv",
                Streams = new MappedStream[]
                {
                    new MappedVideoStream(new StreamInput(0, 0))
                    {
                        Codec = new VideoToolboxCodec("hevc_videotoolbox")
                        {
                            Quality = 18
                        }
                    }
                }
            };

            string actual = generator.GenerateArguments(job);

            StringAssert.Contains(actual, "-c:v:0 hevc_videotoolbox");
            StringAssert.Contains(actual, "-q:v 18");
        }

        [TestMethod]
        public void GenerateArgumentsIncludesStreamLevelColorTags()
        {
            var generator = new FFmpegArgumentGenerator(new ArgumentPropertyReflector());
            var job = new FFmpegJob()
            {
                InputFileName = "source.mkv",
                OutputFileName = "destination.mkv",
                Streams = new MappedStream[]
                {
                    new MappedVideoStream(new StreamInput(0, 0))
                    {
                        Codec = new X265Codec("libx265"),
                        ColorPrimaries = "bt2020",
                        ColorTransfer = "smpte2084",
                        ColorSpace = "bt2020nc",
                        ColorRange = "tv"
                    }
                }
            };

            string actual = generator.GenerateArguments(job);

            StringAssert.Contains(actual, "-color_primaries:v:0 bt2020");
            StringAssert.Contains(actual, "-color_trc:v:0 smpte2084");
            StringAssert.Contains(actual, "-colorspace:v:0 bt2020nc");
            StringAssert.Contains(actual, "-color_range:v:0 tv");
            // Colour tags must not leak into x265-only parameters.
            Assert.IsFalse(actual.Contains("-x265-params"));
        }

        #endregion
    }
}
