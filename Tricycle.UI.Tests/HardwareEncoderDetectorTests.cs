using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;
using Tricycle.Diagnostics;
using Tricycle.Diagnostics.Models;
using Tricycle.Media.FFmpeg.Encoding;
using Tricycle.UI;

namespace Tricycle.UI.Tests
{
    [TestClass]
    public class HardwareEncoderDetectorTests
    {
        const string FFMPEG = "ffmpeg.exe";
        const string ENCODERS_OUTPUT =
            " V....D libx264              libx264 H.264 (codec h264)\n" +
            " V....D hevc_nvenc           NVIDIA NVENC HEVC encoder (codec hevc)\n";

        IProcessRunner _processRunner;
        FfmpegHardwareEncoderDetector _detector;

        [TestInitialize]
        public void Setup()
        {
            _processRunner = Substitute.For<IProcessRunner>();
            _detector = new FfmpegHardwareEncoderDetector(FFMPEG, _processRunner);
        }

        [TestMethod]
        public async Task RunsFfmpegForTheEncoderList()
        {
            _processRunner.Run(FFMPEG, "-hide_banner -encoders", Arg.Any<TimeSpan?>())
                          .Returns(Task.FromResult(new ProcessResult() { OutputData = ENCODERS_OUTPUT }));

            await _detector.DetectAsync();

            await _processRunner.Received(1).Run(FFMPEG, "-hide_banner -encoders", Arg.Any<TimeSpan?>());
        }

        [TestMethod]
        public async Task ParsesTheAvailableEncoders()
        {
            _processRunner.Run(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<TimeSpan?>())
                          .Returns(Task.FromResult(new ProcessResult() { OutputData = ENCODERS_OUTPUT }));

            var result = await _detector.DetectAsync();

            Assert.IsNotNull(result);
            Assert.IsTrue(result.Has(HardwareEncoder.HevcNvenc));
            Assert.IsTrue(result.Has(HardwareEncoder.LibX264));
            Assert.IsFalse(result.Has(HardwareEncoder.H264Qsv));
        }

        [TestMethod]
        public async Task ParsesTheErrorOutputWhenStandardOutputIsEmpty()
        {
            _processRunner.Run(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<TimeSpan?>())
                          .Returns(Task.FromResult(new ProcessResult() { ErrorData = ENCODERS_OUTPUT }));

            var result = await _detector.DetectAsync();

            Assert.IsNotNull(result);
            Assert.IsTrue(result.Has(HardwareEncoder.HevcNvenc));
        }

        [TestMethod]
        public async Task ReturnsNullWhenFfmpegFails()
        {
            _processRunner.When(x => x.Run(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<TimeSpan?>()))
                          .Do(x => throw new InvalidOperationException("no ffmpeg"));

            var result = await _detector.DetectAsync();

            Assert.IsNull(result);
        }

        [TestMethod]
        public async Task ReturnsNullWhenFfmpegPrintsNothing()
        {
            _processRunner.Run(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<TimeSpan?>())
                          .Returns(Task.FromResult(new ProcessResult()));

            var result = await _detector.DetectAsync();

            Assert.IsNull(result);
        }

        [TestMethod]
        public async Task CachesASuccessfulResult()
        {
            _processRunner.Run(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<TimeSpan?>())
                          .Returns(Task.FromResult(new ProcessResult() { OutputData = ENCODERS_OUTPUT }));

            await _detector.DetectAsync();
            await _detector.DetectAsync();

            await _processRunner.Received(1).Run(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<TimeSpan?>());
        }

        [TestMethod]
        public void DetectAsyncDoesNotDeadlockWhenBlockedOnTheUiThread()
        {
            var completion = new TaskCompletionSource<ProcessResult>();

            _processRunner.Run(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<TimeSpan?>())
                          .Returns(completion.Task);

            var context = new NonPumpingSynchronizationContext();
            var previous = SynchronizationContext.Current;

            SynchronizationContext.SetSynchronizationContext(context);

            try
            {
                var detection = _detector.DetectAsync();

                // Complete ffmpeg's task off the blocked thread, like the real
                // process runner does.
                Task.Run(() => completion.SetResult(new ProcessResult() { OutputData = ENCODERS_OUTPUT }));

                // Without ConfigureAwait(false) the continuation is posted to
                // the non-pumping context and this times out.
                bool finished = detection.Wait(TimeSpan.FromSeconds(5));

                Assert.IsTrue(finished, "DetectAsync deadlocked on the synchronization context");
                Assert.IsNotNull(detection.Result);
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(previous);
            }
        }

        /// <summary>
        /// A context that never runs posted work, like a UI thread that is
        /// blocked waiting for an async operation.
        /// </summary>
        sealed class NonPumpingSynchronizationContext : SynchronizationContext
        {
            public override void Post(SendOrPostCallback d, object state)
            {
                // Deliberately never runs the callback.
            }

            public override void Send(SendOrPostCallback d, object state)
            {
                d(state);
            }
        }

        [TestMethod]
        public async Task ReturnsNullWithoutAProcessRunner()
        {
            var detector = new FfmpegHardwareEncoderDetector(FFMPEG, null);

            Assert.IsNull(await detector.DetectAsync());
        }

        [TestMethod]
        public async Task ReturnsNullWithoutAnFfmpegPath()
        {
            var detector = new FfmpegHardwareEncoderDetector(null, _processRunner);

            Assert.IsNull(await detector.DetectAsync());
        }
    }
}
