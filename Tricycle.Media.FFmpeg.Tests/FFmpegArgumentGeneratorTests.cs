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

        #endregion
    }
}
