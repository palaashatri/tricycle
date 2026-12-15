using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Tricycle.Cli.Commands;
using Tricycle.Cli.Queue;

namespace Tricycle.Cli.Tests.Queue
{
    [TestClass]
    public class JobQueueTests
    {
        static TranscodeOptions CreateOptions(string source = "input.mkv")
        {
            return new TranscodeOptions()
            {
                Source = source,
                Output = "output.mp4"
            };
        }

        [TestMethod]
        public void AddAssignsIncrementingIds()
        {
            var queue = new JobQueue();

            var first = queue.Add(CreateOptions("a.mkv"));
            var second = queue.Add(CreateOptions("b.mkv"));

            Assert.AreEqual(1, first.Id);
            Assert.AreEqual(2, second.Id);
            Assert.AreEqual(2, queue.Count);
        }

        [TestMethod]
        public void NextMarksRunningAndCountsAttempt()
        {
            var queue = new JobQueue();

            queue.Add(CreateOptions());

            var job = queue.Next();

            Assert.IsNotNull(job);
            Assert.AreEqual(QueueJobStatus.Running, job.Status);
            Assert.AreEqual(1, job.Attempts);
            Assert.AreEqual(0, queue.RemainingCount);
        }

        [TestMethod]
        public void NextReturnsNullWhenEmpty()
        {
            Assert.IsNull(new JobQueue().Next());
        }

        [TestMethod]
        public void NextSkipsFinishedJobs()
        {
            var queue = new JobQueue();
            var first = queue.Add(CreateOptions("a.mkv"));
            var second = queue.Add(CreateOptions("b.mkv"));

            queue.Next();
            queue.Complete(first.Id);

            var job = queue.Next();

            Assert.AreEqual(second.Id, job.Id);
        }

        [TestMethod]
        public void CompleteSetsStatus()
        {
            var queue = new JobQueue();
            var job = queue.Add(CreateOptions());

            queue.Next();
            Assert.IsTrue(queue.Complete(job.Id));
            Assert.AreEqual(QueueJobStatus.Completed, queue.Get(job.Id).Status);
        }

        [TestMethod]
        public void FailRecordsError()
        {
            var queue = new JobQueue();
            var job = queue.Add(CreateOptions());

            queue.Next();
            Assert.IsTrue(queue.Fail(job.Id, "boom"));
            Assert.AreEqual(QueueJobStatus.Failed, queue.Get(job.Id).Status);
            Assert.AreEqual("boom", queue.Get(job.Id).Error);
        }

        [TestMethod]
        public void CompleteClearsPreviousError()
        {
            var queue = new JobQueue();
            var job = queue.Add(CreateOptions());

            queue.Next();
            queue.Fail(job.Id, "boom");
            queue.Complete(job.Id);

            Assert.IsNull(queue.Get(job.Id).Error);
        }

        [TestMethod]
        public void CancelSetsStatus()
        {
            var queue = new JobQueue();
            var job = queue.Add(CreateOptions());

            Assert.IsTrue(queue.Cancel(job.Id));
            Assert.AreEqual(QueueJobStatus.Cancelled, queue.Get(job.Id).Status);
        }

        [TestMethod]
        public void TransitionReturnsFalseForUnknownId()
        {
            var queue = new JobQueue();

            Assert.IsFalse(queue.Complete(42));
            Assert.IsFalse(queue.Fail(42, "boom"));
        }

        [TestMethod]
        public void RemainingCountOnlyCountsQueuedJobs()
        {
            var queue = new JobQueue();
            var first = queue.Add(CreateOptions("a.mkv"));
            queue.Add(CreateOptions("b.mkv"));

            queue.Next();
            queue.Complete(first.Id);

            Assert.AreEqual(1, queue.RemainingCount);
        }
    }
}
