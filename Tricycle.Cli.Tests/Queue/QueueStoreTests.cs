using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Tricycle.Cli.Commands;
using Tricycle.Cli.Queue;
using Tricycle.IO;
using Tricycle.Models;

namespace Tricycle.Cli.Tests.Queue
{
    [TestClass]
    public class QueueStoreTests
    {
        TempDirectory _temp;
        QueueStore _store;
        JsonSerializer _serializer;

        [TestInitialize]
        public void Setup()
        {
            _temp = new TempDirectory();
            _serializer = new JsonSerializer();
            _store = new QueueStore(_serializer, _temp.GetFileName("queue.json"));
        }

        [TestCleanup]
        public void Cleanup()
        {
            _temp.Dispose();
        }

        static TranscodeOptions CreateOptions()
        {
            return new TranscodeOptions()
            {
                Source = "input.mkv",
                Output = "output.mp4",
                Codec = VideoFormat.Hevc,
                Quality = 18,
                Bitrate = 5000,
                StartTime = TimeSpan.FromSeconds(10),
                EndTime = TimeSpan.FromSeconds(70),
                AudioCopy = true,
                Metadata = new System.Collections.Generic.Dictionary<string, string>()
                {
                    { "title", "Hello" }
                }
            };
        }

        [TestMethod]
        public void LoadMissingFileReturnsEmptyQueue()
        {
            var queue = _store.Load();

            Assert.IsNotNull(queue);
            Assert.AreEqual(0, queue.Count);
        }

        [TestMethod]
        public void SaveCreatesParentDirectory()
        {
            string fileName = Path.Combine(_temp.Path, "nested", "deeper", "queue.json");
            var store = new QueueStore(_serializer, fileName);
            var queue = new JobQueue();

            queue.Add(CreateOptions());
            store.Save(queue);

            Assert.IsTrue(File.Exists(fileName));
        }

        [TestMethod]
        public void SaveAndLoadRoundtripPreservesTheJob()
        {
            var queue = new JobQueue();

            queue.Add(CreateOptions());
            _store.Save(queue);

            var loaded = _store.Load();
            var job = loaded.Jobs.Single();

            Assert.AreEqual(1, job.Id);
            Assert.AreEqual(QueueJobStatus.Queued, job.Status);
            Assert.AreEqual(0, job.Attempts);
            Assert.AreEqual("input.mkv", job.Options.Source);
            Assert.AreEqual("output.mp4", job.Options.Output);
            Assert.AreEqual(VideoFormat.Hevc, job.Options.Codec);
            Assert.AreEqual(18m, job.Options.Quality);
            Assert.AreEqual(5000, job.Options.Bitrate);
            Assert.AreEqual(TimeSpan.FromSeconds(10), job.Options.StartTime);
            Assert.AreEqual(TimeSpan.FromSeconds(70), job.Options.EndTime);
            Assert.IsTrue(job.Options.AudioCopy);
            Assert.AreEqual("Hello", job.Options.Metadata["title"]);
        }

        [TestMethod]
        public void RoundtripPreservesStatusAndAttempts()
        {
            var queue = new JobQueue();

            queue.Add(CreateOptions());
            queue.Next();
            _store.Save(queue);

            var job = _store.Load().Jobs.Single();

            Assert.AreEqual(QueueJobStatus.Running, job.Status);
            Assert.AreEqual(1, job.Attempts);
        }

        [TestMethod]
        public void RoundtripPreservesFailureMessage()
        {
            var queue = new JobQueue();

            queue.Add(CreateOptions());
            queue.Next();
            queue.Fail(1, "ffmpeg exited with code 3");
            _store.Save(queue);

            var job = _store.Load().Jobs.Single();

            Assert.AreEqual(QueueJobStatus.Failed, job.Status);
            Assert.AreEqual("ffmpeg exited with code 3", job.Error);
        }

        [TestMethod]
        public void LoadInvalidJsonThrowsCliException()
        {
            File.WriteAllText(_store.FileName, "{ not json");

            var ex = Assert.ThrowsException<CliException>(() => _store.Load());

            StringAssert.Contains(ex.Message, "could not parse queue file");
        }

        [TestMethod]
        public void LoadNullJobsReturnsEmptyQueue()
        {
            File.WriteAllText(_store.FileName, "{ \"jobs\": null }");

            Assert.AreEqual(0, _store.Load().Count);
        }
    }
}
