using System;
using System.IO;
using System.IO.Abstractions;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tricycle.UI.Tests
{
    [TestClass]
    public class SourceExpanderTests
    {
        string _root;
        IFileSystem _fileSystem;

        [TestInitialize]
        public void Setup()
        {
            _root = Path.Combine(Path.GetTempPath(), "tricycle-source-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            _fileSystem = new FileSystem();
        }

        [TestCleanup]
        public void Cleanup()
        {
            try
            {
                Directory.Delete(_root, true);
            }
            catch
            {
                // Best effort cleanup.
            }
        }

        string CreateFile(string relativePath)
        {
            string path = Path.Combine(_root, relativePath);

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, "test");

            return path;
        }

        [TestMethod]
        public void IsMediaFileIsTrueForEverySupportedExtension()
        {
            foreach (var extension in SourceExpander.MediaExtensions)
            {
                Assert.IsTrue(SourceExpander.IsMediaFile("movie" + extension), extension);
            }
        }

        [TestMethod]
        public void IsMediaFileIsCaseInsensitive()
        {
            Assert.IsTrue(SourceExpander.IsMediaFile("MOVIE.MKV"));
            Assert.IsTrue(SourceExpander.IsMediaFile("movie.Mp4"));
        }

        [TestMethod]
        public void IsMediaFileIsFalseForNonMediaFiles()
        {
            Assert.IsFalse(SourceExpander.IsMediaFile("notes.txt"));
            Assert.IsFalse(SourceExpander.IsMediaFile("subtitle.srt"));
            Assert.IsFalse(SourceExpander.IsMediaFile("README"));
            Assert.IsFalse(SourceExpander.IsMediaFile(null));
            Assert.IsFalse(SourceExpander.IsMediaFile(string.Empty));
        }

        [TestMethod]
        public void ExpandFolderFindsMediaFiles()
        {
            var movie = CreateFile("movie.mkv");
            var clip = CreateFile("clip.mp4");

            var result = SourceExpander.Expand(_root, _fileSystem);

            CollectionAssert.AreEquivalent(new[] { movie, clip }, result.ToArray());
        }

        [TestMethod]
        public void ExpandFolderIgnoresNonMediaFiles()
        {
            CreateFile("movie.mkv");
            CreateFile("notes.txt");
            CreateFile("subtitle.srt");

            var result = SourceExpander.Expand(_root, _fileSystem);

            Assert.AreEqual(1, result.Count);
            Assert.AreEqual("movie.mkv", Path.GetFileName(result[0]));
        }

        [TestMethod]
        public void ExpandFolderIsRecursive()
        {
            var nested = CreateFile(Path.Combine("season 1", "episode 1.mkv"));

            var result = SourceExpander.Expand(_root, _fileSystem);

            CollectionAssert.Contains(result.ToArray(), nested);
        }

        [TestMethod]
        public void ExpandReturnsFilesInDeterministicOrder()
        {
            CreateFile("b.mkv");
            CreateFile("a.mkv");
            CreateFile("c.mp4");

            var first = SourceExpander.Expand(_root, _fileSystem);
            var second = SourceExpander.Expand(_root, _fileSystem);

            CollectionAssert.AreEqual(first.ToArray(), second.ToArray());
            CollectionAssert.AreEqual(new[] { "a.mkv", "b.mkv", "c.mp4" },
                                      first.Select(f => Path.GetFileName(f)).ToArray());
        }

        [TestMethod]
        public void ExpandPatternFindsMatchingFiles()
        {
            var movie = CreateFile("movie.mkv");
            CreateFile("clip.mp4");

            var result = SourceExpander.Expand(Path.Combine(_root, "*.mkv"), _fileSystem);

            CollectionAssert.AreEqual(new[] { movie }, result.ToArray());
        }

        [TestMethod]
        public void ExpandPatternIsCaseInsensitive()
        {
            CreateFile("Movie.MKV");

            var result = SourceExpander.Expand(Path.Combine(_root, "*.mkv"), _fileSystem);

            Assert.AreEqual(1, result.Count);
        }

        [TestMethod]
        public void ExpandPatternOnlyReturnsMediaFiles()
        {
            CreateFile("movie.mkv");
            CreateFile("notes.txt");

            var result = SourceExpander.Expand(Path.Combine(_root, "*"), _fileSystem);

            Assert.AreEqual(1, result.Count);
            Assert.AreEqual("movie.mkv", Path.GetFileName(result[0]));
        }

        [TestMethod]
        public void ExpandRecursivePatternFindsNestedFiles()
        {
            var episode1 = CreateFile(Path.Combine("season 1", "episode 1.mkv"));
            var episode2 = CreateFile(Path.Combine("season 2", "episode 2.mkv"));
            CreateFile(Path.Combine("season 2", "notes.txt"));

            var result = SourceExpander.Expand(Path.Combine(_root, "**", "*.mkv"), _fileSystem);

            CollectionAssert.AreEquivalent(new[] { episode1, episode2 }, result.ToArray());
        }

        [TestMethod]
        public void ExpandPatternSupportsWildcardDirectories()
        {
            var episode1 = CreateFile(Path.Combine("season 1", "episode 1.mkv"));
            var episode2 = CreateFile(Path.Combine("season 2", "episode 2.mkv"));

            var result = SourceExpander.Expand(Path.Combine(_root, "season *", "*.mkv"), _fileSystem);

            CollectionAssert.AreEquivalent(new[] { episode1, episode2 }, result.ToArray());
        }

        [TestMethod]
        public void ExpandPatternSupportsSingleCharacterWildcards()
        {
            var episode1 = CreateFile("ep1.mkv");
            CreateFile("ep10.mkv");

            var result = SourceExpander.Expand(Path.Combine(_root, "ep?.mkv"), _fileSystem);

            CollectionAssert.AreEqual(new[] { episode1 }, result.ToArray());
        }

        [TestMethod]
        public void ExpandReturnsNothingForAnEmptyFolder()
        {
            var result = SourceExpander.Expand(_root, _fileSystem);

            Assert.AreEqual(0, result.Count);
        }

        [TestMethod]
        public void ExpandReturnsNothingWhenNoFileMatchesThePattern()
        {
            CreateFile("movie.mkv");

            var result = SourceExpander.Expand(Path.Combine(_root, "*.avi"), _fileSystem);

            Assert.AreEqual(0, result.Count);
        }

        [TestMethod]
        public void ExpandReturnsNothingForAMissingPath()
        {
            var result = SourceExpander.Expand(Path.Combine(_root, "does not exist"), _fileSystem);

            Assert.AreEqual(0, result.Count);
        }

        [TestMethod]
        public void ExpandReturnsAnExplicitFileEvenWithoutAMediaExtension()
        {
            var notes = CreateFile("notes.txt");

            var result = SourceExpander.Expand(notes, _fileSystem);

            CollectionAssert.AreEqual(new[] { notes }, result.ToArray());
        }

        [TestMethod]
        public void ExpandTrimsSurroundingQuotes()
        {
            CreateFile("movie.mkv");

            var result = SourceExpander.Expand($"\"{_root}\"", _fileSystem);

            Assert.AreEqual(1, result.Count);
        }

        [TestMethod]
        public void ExpandReturnsNothingForNullOrWhiteSpace()
        {
            Assert.AreEqual(0, SourceExpander.Expand(null, _fileSystem).Count);
            Assert.AreEqual(0, SourceExpander.Expand("   ", _fileSystem).Count);
        }

        [TestMethod]
        public void IsPatternDetectsWildcards()
        {
            Assert.IsTrue(SourceExpander.IsPattern("*.mkv"));
            Assert.IsTrue(SourceExpander.IsPattern(@"C:\Videos\**\*.mp4"));
            Assert.IsTrue(SourceExpander.IsPattern("episode?.mkv"));
            Assert.IsFalse(SourceExpander.IsPattern(@"C:\Videos\movie.mkv"));
            Assert.IsFalse(SourceExpander.IsPattern(null));
        }

        [TestMethod]
        public void NormalizeTrimsWhitespaceAndQuotes()
        {
            Assert.AreEqual(@"C:\Videos", SourceExpander.Normalize(@"  ""C:\Videos""  "));
            Assert.AreEqual(@"C:\Videos", SourceExpander.Normalize(@"'C:\Videos'"));
            Assert.AreEqual(@"C:\Videos", SourceExpander.Normalize(@"C:\Videos"));
            Assert.IsNull(SourceExpander.Normalize(null));
        }
    }
}
