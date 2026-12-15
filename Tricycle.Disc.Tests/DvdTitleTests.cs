using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tricycle.Disc.Tests
{
    [TestClass]
    public class DvdTitleTests
    {
        [TestMethod]
        public void TestGroupsDvdVobsByTitleSet()
        {
            using (var disc = DiscFixtures.CreateDvdFixture())
            {
                var titles = DiscTitleReader.EnumerateTitles(disc.Root);

                Assert.AreEqual(2, titles.Count);

                Assert.AreEqual("01", titles[0].Id);
                Assert.AreEqual("DVD title 1", titles[0].Name);
                CollectionAssert.AreEqual(
                    new[]
                    {
                        disc.PathOf("VIDEO_TS", "VTS_01_1.VOB"),
                        disc.PathOf("VIDEO_TS", "VTS_01_2.VOB")
                    },
                    new List<string>(titles[0].Files));

                Assert.AreEqual("02", titles[1].Id);
                CollectionAssert.AreEqual(
                    new[]
                    {
                        disc.PathOf("VIDEO_TS", "VTS_02_1.VOB"),
                        disc.PathOf("VIDEO_TS", "VTS_02_3.VOB")
                    },
                    new List<string>(titles[1].Files));

                Assert.IsNull(titles[0].Duration);
                Assert.AreEqual(0, titles[0].Chapters.Count);
            }
        }

        [TestMethod]
        public void TestReadsDvdIfoDurationAndChapters()
        {
            // Three cells of 10, 20 and 30 seconds; two programs starting at
            // cells 1 and 2; PGC time 1:30.
            var ifo = DiscFixtures.BuildVtsIfo(
                new byte[] { 1, 2 },
                new[]
                {
                    TimeSpan.FromSeconds(10),
                    TimeSpan.FromSeconds(20),
                    TimeSpan.FromSeconds(30)
                },
                TimeSpan.FromSeconds(90));

            using (var disc = DiscFixtures.CreateDvdFixture(ifo))
            {
                var titles = DiscTitleReader.EnumerateTitles(disc.Root);

                Assert.AreEqual(TimeSpan.FromSeconds(90), titles[0].Duration);
                CollectionAssert.AreEqual(
                    new[]
                    {
                        new Chapter(TimeSpan.Zero, "Chapter 1"),
                        new Chapter(TimeSpan.FromSeconds(10), "Chapter 2")
                    },
                    new List<Chapter>(titles[0].Chapters));

                // Title set 2 has no IFO.
                Assert.IsNull(titles[1].Duration);
                Assert.AreEqual(0, titles[1].Chapters.Count);
            }
        }

        [TestMethod]
        public void TestAngleBlockCellsAreNotCountedTwice()
        {
            var ifo = DiscFixtures.BuildVtsIfo(
                new byte[] { 1, 3 },
                new[]
                {
                    TimeSpan.FromSeconds(10),
                    TimeSpan.FromSeconds(20),
                    TimeSpan.FromSeconds(30)
                },
                TimeSpan.FromSeconds(60),
                angleBlock: true);

            using (var disc = DiscFixtures.CreateDvdFixture(ifo))
            {
                var titles = DiscTitleReader.EnumerateTitles(disc.Root);

                // Cell 2 belongs to the same angle block as cell 1, so
                // chapter 2 starts after 10 seconds, not 30.
                Assert.AreEqual(TimeSpan.FromSeconds(10), titles[0].Chapters[1].Start);
            }
        }

        [TestMethod]
        public void TestPgcTimeFallsBackToCellTimes()
        {
            var ifo = DiscFixtures.BuildVtsIfo(
                new byte[] { 1 },
                new[] { TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(20) },
                TimeSpan.Zero);

            using (var disc = DiscFixtures.CreateDvdFixture(ifo))
            {
                var titles = DiscTitleReader.EnumerateTitles(disc.Root);

                Assert.AreEqual(TimeSpan.FromSeconds(30), titles[0].Duration);
            }
        }

        [TestMethod]
        public void TestDvdFrameTimingIsIncluded()
        {
            // One second plus 15 frames at 30 fps.
            var ifo = DiscFixtures.BuildVtsIfo(
                new byte[] { 1 },
                new[] { TimeSpan.Zero },
                TimeSpan.FromSeconds(1),
                pgcFrameByte: 0xC0 | 0x15);

            using (var disc = DiscFixtures.CreateDvdFixture(ifo))
            {
                var titles = DiscTitleReader.EnumerateTitles(disc.Root);

                Assert.AreEqual(TimeSpan.FromMilliseconds(1500), titles[0].Duration);
            }
        }

        [TestMethod]
        public void TestTruncatedOrInvalidIfoIsIgnored()
        {
            var valid = DiscFixtures.BuildVtsIfo(
                new byte[] { 1 },
                new[] { TimeSpan.FromSeconds(10) },
                TimeSpan.FromSeconds(10));

            var hugeSector = (byte[])valid.Clone();
            hugeSector[0xCC] = 0xFF;
            hugeSector[0xCD] = 0xFF;
            hugeSector[0xCE] = 0xFF;
            hugeSector[0xCF] = 0xFF;

            var invalidIfos = new[]
            {
                Encoding.ASCII.GetBytes("DVDVIDEO-VTS"),
                new byte[2048],
                DiscFixtures.Truncate(valid, 2050),
                hugeSector,
                // Valid header but no PGC programs.
                DiscFixtures.BuildVtsIfo(new byte[0], new TimeSpan[0], TimeSpan.Zero)
            };

            foreach (var ifo in invalidIfos)
            {
                using (var disc = DiscFixtures.CreateDvdFixture(ifo))
                {
                    var titles = DiscTitleReader.EnumerateTitles(disc.Root);

                    Assert.AreEqual(2, titles.Count);
                    Assert.AreEqual("01", titles[0].Id);
                    Assert.IsFalse(titles[0].Files.Count == 0);
                    Assert.IsNull(titles[0].Duration);
                    Assert.AreEqual(0, titles[0].Chapters.Count);
                }
            }
        }

        [TestMethod]
        public void TestAcceptsVideoTsDirectoryDirectly()
        {
            using (var disc = DiscFixtures.CreateDvdFixture())
            {
                var titles = DiscTitleReader.EnumerateTitles(disc.PathOf("VIDEO_TS"));

                Assert.AreEqual(2, titles.Count);
            }
        }

        [TestMethod]
        public void TestDvdTitleSetsAreOrderedNumerically()
        {
            using (var disc = new TempDirectory())
            {
                disc.CreateDirectory("VIDEO_TS");
                disc.WriteText("ten", "VIDEO_TS", "VTS_10_1.VOB");
                disc.WriteText("two part 3", "VIDEO_TS", "VTS_2_3.VOB");
                disc.WriteText("two part 1", "VIDEO_TS", "VTS_2_1.VOB");

                var titles = DiscTitleReader.EnumerateTitles(disc.Root);

                Assert.AreEqual(2, titles.Count);
                Assert.AreEqual("02", titles[0].Id);
                Assert.AreEqual("10", titles[1].Id);
                CollectionAssert.AreEqual(
                    new[]
                    {
                        disc.PathOf("VIDEO_TS", "VTS_2_1.VOB"),
                        disc.PathOf("VIDEO_TS", "VTS_2_3.VOB")
                    },
                    new List<string>(titles[0].Files));
            }
        }
    }
}
