using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tricycle.Disc.Tests
{
    [TestClass]
    public class BluRayTitleTests
    {
        [TestMethod]
        public void TestEnumeratesBluRayTitlesWithChapters()
        {
            using (var disc = DiscFixtures.CreateBluRayFixture())
            {
                disc.WriteFile(
                    DiscFixtures.BuildMpls(
                        new (string, uint, uint)[]
                        {
                            ("00000", 0u, 45000u * 60),
                            ("00002", 45000u * 60, 45000u * 90)
                        },
                        new (byte, uint)[]
                        {
                            (DiscFixtures.ChapterMark, 0u),
                            (2, 45000u * 5), // not a chapter
                            (DiscFixtures.ChapterMark, 45000u * 30)
                        }),
                    "BDMV", "PLAYLIST", "00001.mpls");

                var titles = DiscTitleReader.EnumerateTitles(disc.Root);

                Assert.AreEqual(1, titles.Count);
                var title = titles[0];
                Assert.AreEqual("00001", title.Id);
                Assert.AreEqual("Blu-ray title 1", title.Name);
                Assert.AreEqual(TimeSpan.FromSeconds(90), title.Duration);
                CollectionAssert.AreEqual(
                    new[]
                    {
                        disc.PathOf("BDMV", "STREAM", "00000.m2ts"),
                        disc.PathOf("BDMV", "STREAM", "00002.m2ts")
                    },
                    new List<string>(title.Files));
                CollectionAssert.AreEqual(
                    new[]
                    {
                        new Chapter(TimeSpan.Zero, "Chapter 1"),
                        new Chapter(TimeSpan.FromSeconds(30), "Chapter 2")
                    },
                    new List<Chapter>(title.Chapters));
            }
        }

        [TestMethod]
        public void TestBluRayFilesFollowPlayOrderAndAreDeduplicated()
        {
            using (var disc = new TempDirectory())
            {
                disc.CreateDirectory("BDMV", "PLAYLIST");
                disc.WriteFile(
                    DiscFixtures.BuildMpls(
                        new (string, uint, uint)[]
                        {
                            ("00002", 0u, 100u),
                            ("00000", 100u, 200u),
                            ("00002", 200u, 300u)
                        },
                        new (byte, uint)[0]),
                    "BDMV", "PLAYLIST", "00005.mpls");

                var titles = DiscTitleReader.EnumerateTitles(disc.Root);

                Assert.AreEqual(1, titles.Count);
                Assert.AreEqual("Blu-ray title 5", titles[0].Name);
                Assert.AreEqual(0, titles[0].Chapters.Count);
                CollectionAssert.AreEqual(
                    new[]
                    {
                        disc.PathOf("BDMV", "STREAM", "00002.m2ts"),
                        disc.PathOf("BDMV", "STREAM", "00000.m2ts")
                    },
                    new List<string>(titles[0].Files));
            }
        }

        [TestMethod]
        public void TestSortsBluRayPlaylistsByName()
        {
            using (var disc = new TempDirectory())
            {
                disc.CreateDirectory("BDMV", "PLAYLIST");
                disc.WriteFile(
                    DiscFixtures.BuildMpls(
                        new (string, uint, uint)[] { ("00000", 0u, 1u) },
                        new (byte, uint)[0]),
                    "BDMV", "PLAYLIST", "00002.mpls");
                disc.WriteFile(
                    DiscFixtures.BuildMpls(
                        new (string, uint, uint)[] { ("00000", 0u, 1u) },
                        new (byte, uint)[0]),
                    "BDMV", "PLAYLIST", "00001.mpls");

                var titles = DiscTitleReader.EnumerateTitles(disc.Root);

                Assert.AreEqual(2, titles.Count);
                Assert.AreEqual("00001", titles[0].Id);
                Assert.AreEqual("00002", titles[1].Id);
            }
        }

        [TestMethod]
        public void TestSkipsMalformedAndTruncatedPlaylists()
        {
            using (var disc = new TempDirectory())
            {
                disc.CreateDirectory("BDMV", "PLAYLIST");

                var valid = DiscFixtures.BuildMpls(
                    new (string, uint, uint)[] { ("00000", 0u, 45000u) },
                    new (byte, uint)[] { (DiscFixtures.ChapterMark, 0u) });

                disc.WriteFile(valid, "BDMV", "PLAYLIST", "00001.mpls");
                disc.WriteText("garbage file", "BDMV", "PLAYLIST", "00002.mpls");
                disc.WriteFile(DiscFixtures.Truncate(valid, 10), "BDMV", "PLAYLIST", "00003.mpls");
                disc.WriteText("MPLS0200", "BDMV", "PLAYLIST", "00004.mpls");

                // Absurd counts must not allocate or loop forever.
                var huge = (byte[])valid.Clone();
                huge[46] = 0xFF;
                huge[47] = 0xFF;
                disc.WriteFile(huge, "BDMV", "PLAYLIST", "00005.mpls");

                // A playlist without play items is not a title.
                disc.WriteFile(
                    DiscFixtures.BuildMpls(new (string, uint, uint)[0], new (byte, uint)[0]),
                    "BDMV", "PLAYLIST", "00006.mpls");

                var titles = DiscTitleReader.EnumerateTitles(disc.Root);

                Assert.AreEqual(1, titles.Count);
                Assert.AreEqual("00001", titles[0].Id);
            }
        }

        [TestMethod]
        public void TestBrokenMarkSectionKeepsTitleWithoutChapters()
        {
            using (var disc = new TempDirectory())
            {
                disc.CreateDirectory("BDMV", "PLAYLIST");

                var valid = DiscFixtures.BuildMpls(
                    new (string, uint, uint)[] { ("00000", 0u, 45000u) },
                    new (byte, uint)[] { (DiscFixtures.ChapterMark, 0u) });

                // Cut the last byte off the mark section.
                disc.WriteFile(
                    DiscFixtures.Truncate(valid, valid.Length - 1),
                    "BDMV", "PLAYLIST", "00001.mpls");

                var titles = DiscTitleReader.EnumerateTitles(disc.Root);

                Assert.AreEqual(1, titles.Count);
                Assert.AreEqual(0, titles[0].Chapters.Count);
            }
        }

        [TestMethod]
        public void TestBluRayWithoutPlaylistDirectoryHasNoTitles()
        {
            using (var disc = new TempDirectory())
            {
                disc.CreateDirectory("BDMV", "STREAM");

                Assert.AreEqual(0, DiscTitleReader.EnumerateTitles(disc.Root).Count);
            }
        }

        [TestMethod]
        public void TestAcceptsBdmvDirectoryDirectly()
        {
            using (var disc = DiscFixtures.CreateBluRayFixture())
            {
                disc.WriteFile(
                    DiscFixtures.BuildMpls(
                        new (string, uint, uint)[] { ("00000", 0u, 45000u) },
                        new (byte, uint)[0]),
                    "BDMV", "PLAYLIST", "00001.mpls");

                var titles = DiscTitleReader.EnumerateTitles(disc.PathOf("BDMV"));

                Assert.AreEqual(1, titles.Count);
                Assert.AreEqual("00001", titles[0].Id);
            }
        }

        [TestMethod]
        public void TestBluRayIgnoresFilesThatAreNotPlaylists()
        {
            using (var disc = new TempDirectory())
            {
                disc.CreateDirectory("BDMV", "PLAYLIST");
                disc.WriteText("notes", "BDMV", "PLAYLIST", "notes.txt");
                disc.WriteText("backup", "BDMV", "PLAYLIST", "00001.mpls.bak");
                disc.WriteFile(
                    DiscFixtures.BuildMpls(
                        new (string, uint, uint)[] { ("00000", 0u, 45000u) },
                        new (byte, uint)[0]),
                    "BDMV", "PLAYLIST", "00002.mpls");

                var titles = DiscTitleReader.EnumerateTitles(disc.Root);

                Assert.AreEqual(1, titles.Count);
                Assert.AreEqual("00002", titles[0].Id);
            }
        }

        [TestMethod]
        public void TestBluRayPlaylistMagicIsRequired()
        {
            using (var disc = new TempDirectory())
            {
                disc.CreateDirectory("BDMV", "PLAYLIST");

                var valid = DiscFixtures.BuildMpls(
                    new (string, uint, uint)[] { ("00000", 0u, 45000u) },
                    new (byte, uint)[0]);
                valid[0] = (byte)'X';
                disc.WriteFile(valid, "BDMV", "PLAYLIST", "00001.mpls");

                Assert.AreEqual(0, DiscTitleReader.EnumerateTitles(disc.Root).Count);
            }
        }
    }
}
