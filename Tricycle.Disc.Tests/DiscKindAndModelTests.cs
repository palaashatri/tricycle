using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tricycle.Disc.Tests
{
    [TestClass]
    public class DiscKindAndModelTests
    {
        [TestMethod]
        public void TestDetectFindsDvdAndBluRayStructures()
        {
            using (var disc = new TempDirectory())
            {
                Assert.IsNull(DiscKindDetector.Detect(disc.Root));

                disc.CreateDirectory("VIDEO_TS");
                Assert.AreEqual(DiscKind.Dvd, DiscKindDetector.Detect(disc.Root));
                Assert.AreEqual(DiscKind.Dvd, DiscKindDetector.Detect(disc.PathOf("VIDEO_TS")));

                disc.CreateDirectory("BDMV");
                // A DVD structure wins when both are present.
                Assert.AreEqual(DiscKind.Dvd, DiscKindDetector.Detect(disc.Root));

                Assert.AreEqual(DiscKind.BluRay, DiscKindDetector.Detect(disc.PathOf("BDMV")));
                Assert.AreEqual(
                    DiscKind.BluRay,
                    DiscKindDetector.Detect(disc.PathOf("BDMV") + Path.DirectorySeparatorChar));
            }
        }

        [TestMethod]
        public void TestDetectFindsBluRayWithoutDvd()
        {
            using (var disc = new TempDirectory())
            {
                disc.CreateDirectory("BDMV");

                Assert.AreEqual(DiscKind.BluRay, DiscKindDetector.Detect(disc.Root));
            }
        }

        [TestMethod]
        public void TestRejectsNonDiscFolders()
        {
            using (var disc = new TempDirectory())
            {
                disc.WriteText("junk", "notes.txt");

                var error = Assert.ThrowsException<DiscFormatException>(
                    () => DiscTitleReader.EnumerateTitles(disc.Root));

                Assert.AreEqual(disc.Root, error.Path);
                StringAssert.Contains(error.Message, "not a DVD or Blu-ray disc");
            }
        }

        [TestMethod]
        public void TestEmptyDiscStructuresReturnNoTitles()
        {
            using (var disc = new TempDirectory())
            {
                disc.CreateDirectory("BDMV", "PLAYLIST");
                disc.CreateDirectory("VIDEO_TS");

                Assert.AreEqual(0, DiscTitleReader.EnumerateTitles(disc.Root).Count);
                Assert.AreEqual(0, DiscTitleReader.EnumerateTitles(disc.PathOf("BDMV")).Count);
            }
        }

        [TestMethod]
        public void TestNullArgumentsThrow()
        {
            Assert.ThrowsException<ArgumentNullException>(
                () => DiscTitleReader.EnumerateTitles(null));
            Assert.ThrowsException<ArgumentNullException>(
                () => DiscKindDetector.Detect(null));
        }

        [TestMethod]
        public void TestChapterAndTitleEquality()
        {
            var chapter = new Chapter(TimeSpan.FromSeconds(5), "Chapter 1");

            Assert.AreEqual(chapter, new Chapter(TimeSpan.FromSeconds(5), "Chapter 1"));
            Assert.AreNotEqual(chapter, new Chapter(TimeSpan.FromSeconds(6), "Chapter 1"));
            Assert.AreNotEqual(chapter, new Chapter(TimeSpan.FromSeconds(5), "Chapter 2"));

            var title = new DiscTitle(
                "00001",
                "Blu-ray title 1",
                new[] { "a.m2ts" },
                TimeSpan.FromSeconds(10),
                new[] { chapter });

            Assert.AreEqual(
                title,
                new DiscTitle(
                    "00001",
                    "Blu-ray title 1",
                    new[] { "a.m2ts" },
                    TimeSpan.FromSeconds(10),
                    new[] { chapter }));
            Assert.AreNotEqual(
                title,
                new DiscTitle(
                    "00002",
                    "Blu-ray title 1",
                    new[] { "a.m2ts" },
                    TimeSpan.FromSeconds(10),
                    new[] { chapter }));
            Assert.AreNotEqual(
                title,
                new DiscTitle(
                    "00001",
                    "Blu-ray title 1",
                    new[] { "b.m2ts" },
                    TimeSpan.FromSeconds(10),
                    new[] { chapter }));
            Assert.AreNotEqual(
                title,
                new DiscTitle(
                    "00001",
                    "Blu-ray title 1",
                    new[] { "a.m2ts" },
                    null,
                    new[] { chapter }));
        }

        [TestMethod]
        public void TestDiscTitleCopiesItsCollections()
        {
            var files = new[] { "a.m2ts" };
            var chapters = new[] { new Chapter(TimeSpan.Zero, "Chapter 1") };

            var title = new DiscTitle("00001", "Blu-ray title 1", files, null, chapters);

            files[0] = "changed.m2ts";
            chapters[0] = new Chapter(TimeSpan.FromSeconds(1), "Chapter 2");

            Assert.AreEqual("a.m2ts", title.Files[0]);
            Assert.AreEqual("Chapter 1", title.Chapters[0].Title);
        }
    }
}
