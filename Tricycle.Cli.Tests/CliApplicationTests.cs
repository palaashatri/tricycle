using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;
using Tricycle.Diagnostics;
using Tricycle.Diagnostics.Models;
using Tricycle.IO;
using Tricycle.Media;
using Tricycle.Media.FFmpeg;
using Tricycle.Media.FFmpeg.Models.Config;
using Tricycle.Media.FFmpeg.Serialization.Argument;
using Tricycle.Cli.Services;

namespace Tricycle.Cli.Tests
{
    [TestClass]
    public class CliApplicationTests
    {
        StringWriter _output;
        StringWriter _error;
        IMediaInspector _inspector;
        IProcessRunner _processRunner;
        CliApplication _application;
        TempDirectory _temp;

        [TestInitialize]
        public void Setup()
        {
            _temp = new TempDirectory();
            _output = new StringWriter();
            _error = new StringWriter();
            _inspector = Substitute.For<IMediaInspector>();
            _processRunner = Substitute.For<IProcessRunner>();

            _inspector.Inspect(Arg.Any<string>()).Returns(Task.FromResult(TestMedia.Create()));
            _processRunner.Run(Arg.Any<string>(), Arg.Any<string>())
                          .Returns(Task.FromResult(new ProcessResult() { ExitCode = 0 }));

            _application = new CliApplication(_output,
                                              _error,
                                              _inspector,
                                              new FFmpegArgumentGenerator(new ArgumentPropertyReflector()),
                                              new InMemoryConfigManager<FFmpegConfig>(DefaultFFmpegConfig.Create()),
                                              _processRunner,
                                              new JsonSerializer(),
                                              "1.2.3");
        }

        [TestCleanup]
        public void Cleanup()
        {
            _temp.Dispose();
        }

        int Run(params string[] args)
        {
            return _application.Run(args);
        }

        string Output => _output.ToString();

        string Error => _error.ToString();

        [TestMethod]
        public void HelpReturnsZeroAndPrintsUsage()
        {
            Assert.AreEqual(0, Run("--help"));
            StringAssert.Contains(Output, "Usage:");
            StringAssert.Contains(Output, "tricycle <command>");
        }

        [TestMethod]
        public void VersionPrintsVersion()
        {
            Assert.AreEqual(0, Run("--version"));
            StringAssert.Contains(Output, "tricycle 1.2.3");
        }

        [TestMethod]
        public void UnknownCommandReturnsUsageError()
        {
            Assert.AreEqual(ExitCodes.UsageError, Run("banana"));
            StringAssert.Contains(Error, "error: unknown command 'banana'");
            StringAssert.Contains(Error, "Usage:");
        }

        [TestMethod]
        public void MissingRequiredOptionReturnsUsageError()
        {
            Assert.AreEqual(ExitCodes.UsageError, Run("plan", "input.mkv"));
            StringAssert.Contains(Error, "missing required option '--output'");
        }

        [TestMethod]
        public void ProbePrintsStreams()
        {
            Assert.AreEqual(0, Run("probe", "input.mkv"));
            StringAssert.Contains(Output, "File: input.mkv");
            StringAssert.Contains(Output, "Format: Matroska / WebM");
            StringAssert.Contains(Output, "Duration: 00:01:30.000");
            StringAssert.Contains(Output, "Video #0: hevc 1920x1080 10-bit");
            StringAssert.Contains(Output, "Audio #1: aac 2 ch [eng]");
        }

        [TestMethod]
        public void ProbeJsonPrintsJson()
        {
            Assert.AreEqual(0, Run("probe", "input.mkv", "--json"));
            StringAssert.Contains(Output, "\"fileName\": \"input.mkv\"");
            StringAssert.Contains(Output, "\"streams\"");
            StringAssert.Contains(Output, "\"type\": \"video\"");
        }

        [TestMethod]
        public void ProbeReturnsFailureWhenMediaIsNull()
        {
            _inspector.Inspect("missing.mkv").Returns(Task.FromResult<Tricycle.Models.Media.MediaInfo>(null));

            Assert.AreEqual(ExitCodes.Failure, Run("probe", "missing.mkv"));
            StringAssert.Contains(Error, "could not read media information from 'missing.mkv'");
        }

        [TestMethod]
        public void ProbeReturnsFailureWhenInspectorThrows()
        {
            _inspector.Inspect("broken.mkv").Returns<Tricycle.Models.Media.MediaInfo>(
                _ => throw new InvalidOperationException("ffprobe not found"));

            Assert.AreEqual(ExitCodes.Failure, Run("probe", "broken.mkv"));
            StringAssert.Contains(Error, "could not inspect 'broken.mkv': ffprobe not found");
        }

        [TestMethod]
        public void PlanPrintsFFmpegArguments()
        {
            Assert.AreEqual(0, Run("plan", "input.mkv", "--output", "output.mp4"));
            StringAssert.StartsWith(Output, "ffmpeg ");
            StringAssert.Contains(Output, "-i \"input.mkv\"");
            StringAssert.Contains(Output, "-c:v:0 libx264");
            StringAssert.Contains(Output, "-f mp4");
        }

        [TestMethod]
        public void PlanJsonPrintsArguments()
        {
            Assert.AreEqual(0, Run("plan", "input.mkv", "--output", "output.mp4", "--json"));
            StringAssert.Contains(Output, "\"source\": \"input.mkv\"");
            StringAssert.Contains(Output, "\"destination\": \"output.mp4\"");
            StringAssert.Contains(Output, "\"arguments\"");
        }

        [TestMethod]
        public void ConvertReturnsFFmpegExitCode()
        {
            _processRunner.Run(Arg.Any<string>(), Arg.Any<string>())
                          .Returns(Task.FromResult(new ProcessResult() { ExitCode = 7 }));

            Assert.AreEqual(7, Run("convert", "input.mkv", "--output", "output.mp4"));
        }

        [TestMethod]
        public void ConvertUsesCustomFFmpegPath()
        {
            Run("convert", "input.mkv", "--output", "output.mp4", "--ffmpeg", "custom-ffmpeg");

            _ = _processRunner.Received(1).Run("custom-ffmpeg", Arg.Any<string>());
        }

        [TestMethod]
        public void ConvertPrintsFFmpegErrorOutput()
        {
            _processRunner.Run(Arg.Any<string>(), Arg.Any<string>())
                          .Returns(Task.FromResult(new ProcessResult()
                          {
                              ExitCode = 1,
                              ErrorData = "conversion failed\r\n"
                          }));

            Assert.AreEqual(1, Run("convert", "input.mkv", "--output", "output.mp4"));
            StringAssert.Contains(Error, "conversion failed");
        }

        [TestMethod]
        public void ConvertReturnsFailureWhenFFmpegCannotBeStarted()
        {
            _processRunner.Run(Arg.Any<string>(), Arg.Any<string>())
                          .Returns<Task<ProcessResult>>(_ => throw new InvalidOperationException("no ffmpeg"));

            Assert.AreEqual(ExitCodes.Failure, Run("convert", "input.mkv", "--output", "output.mp4"));
            StringAssert.Contains(Error, "could not run 'ffmpeg': no ffmpeg");
        }

        [TestMethod]
        public void QueueAddAndListRoundtrip()
        {
            string queueFile = _temp.GetFileName("queue.json");

            Assert.AreEqual(0, Run("queue", "add", "input.mkv", "--output", "out.mp4", "--file", queueFile));
            StringAssert.Contains(Output, "Added job 1");

            Assert.AreEqual(0, Run("queue", "list", "--file", queueFile));
            StringAssert.Contains(Output, "#1");
            StringAssert.Contains(Output, "queued");
            StringAssert.Contains(Output, "input.mkv -> out.mp4");
            StringAssert.Contains(Output, "1 job(s)");
        }

        [TestMethod]
        public void QueueListReportsEmptyQueue()
        {
            Assert.AreEqual(0, Run("queue", "list", "--file", _temp.GetFileName("missing.json")));
            StringAssert.Contains(Output, "0 job(s)");
        }

        [TestMethod]
        public void QueueRunCompletesEveryJob()
        {
            string queueFile = _temp.GetFileName("queue.json");

            Run("queue", "add", "a.mkv", "--output", "a.mp4", "--file", queueFile);
            Run("queue", "add", "b.mkv", "--output", "b.mp4", "--file", queueFile);

            Assert.AreEqual(0, Run("queue", "run", "--file", queueFile));
            StringAssert.Contains(Output, "Job 1 completed");
            StringAssert.Contains(Output, "Job 2 completed");

            _ = _processRunner.Received(2).Run(Arg.Any<string>(), Arg.Any<string>());

            Run("queue", "list", "--file", queueFile);
            StringAssert.Contains(Output, "completed");
        }

        [TestMethod]
        public void QueueRunContinuesAfterFailureAndReturnsOne()
        {
            string queueFile = _temp.GetFileName("queue.json");

            Run("queue", "add", "a.mkv", "--output", "a.mp4", "--file", queueFile);
            Run("queue", "add", "b.mkv", "--output", "b.mp4", "--file", queueFile);

            _processRunner.Run(Arg.Any<string>(), Arg.Any<string>())
                          .Returns(Task.FromResult(new ProcessResult() { ExitCode = 3 }),
                                   Task.FromResult(new ProcessResult() { ExitCode = 0 }));

            Assert.AreEqual(ExitCodes.Failure, Run("queue", "run", "--file", queueFile));
            StringAssert.Contains(Error, "Job 1 failed: ffmpeg exited with code 3");
            StringAssert.Contains(Output, "Job 2 completed");
        }

        [TestMethod]
        public void QueueRunRecordsProbeFailure()
        {
            string queueFile = _temp.GetFileName("queue.json");

            _inspector.Inspect("missing.mkv").Returns(Task.FromResult<Tricycle.Models.Media.MediaInfo>(null));
            Run("queue", "add", "missing.mkv", "--output", "out.mp4", "--file", queueFile);

            Assert.AreEqual(ExitCodes.Failure, Run("queue", "run", "--file", queueFile));
            StringAssert.Contains(Error, "Job 1 failed: could not read media information from 'missing.mkv'");
        }

        [TestMethod]
        public void QueueRunReportsEmptyQueue()
        {
            Assert.AreEqual(0, Run("queue", "run", "--file", _temp.GetFileName("empty.json")));
            StringAssert.Contains(Output, "The queue is empty.");
        }

        [TestMethod]
        public void QueueRunFailsJobsWithoutOptions()
        {
            string queueFile = _temp.GetFileName("malformed.json");

            File.WriteAllText(queueFile, "{ \"jobs\": [ { \"id\": 1, \"status\": \"queued\" } ] }");

            Assert.AreEqual(ExitCodes.Failure, Run("queue", "run", "--file", queueFile));
            StringAssert.Contains(Error, "Job 1 failed: the job has no options");
        }
    }
}
