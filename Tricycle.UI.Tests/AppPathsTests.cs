using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tricycle.UI.Tests
{
    [TestClass]
    public class AppPathsTests
    {
        const string ExecutableDirectory = @"C:\Apps\Tricycle";
        const string ConfigDirectory = @"C:\Users\fred\AppData\Roaming\Tricycle";
        const string LogDirectory = @"C:\Users\fred\AppData\Local\Tricycle\Logs";

        [TestMethod]
        public void MarkerFileNameIsTricyclePortable()
        {
            Assert.AreEqual("tricycle.portable", AppPaths.PortableMarkerFileName);
        }

        [TestMethod]
        public void IsPortableIsTrueWhenTheMarkerExists()
        {
            string expected = Path.Combine(ExecutableDirectory, AppPaths.PortableMarkerFileName);

            Assert.IsTrue(AppPaths.IsPortable(ExecutableDirectory, f => f == expected));
        }

        [TestMethod]
        public void IsPortableIsFalseWhenTheMarkerIsMissing()
        {
            Assert.IsFalse(AppPaths.IsPortable(ExecutableDirectory, f => false));
        }

        [TestMethod]
        public void IsPortableChecksNextToTheExecutable()
        {
            string checkedPath = null;

            AppPaths.IsPortable(ExecutableDirectory, f =>
            {
                checkedPath = f;
                return false;
            });

            Assert.AreEqual(Path.Combine(ExecutableDirectory, AppPaths.PortableMarkerFileName), checkedPath);
        }

        [TestMethod]
        public void IsPortableIsFalseForAnEmptyExecutableDirectory()
        {
            Assert.IsFalse(AppPaths.IsPortable(null, f => true));
            Assert.IsFalse(AppPaths.IsPortable(string.Empty, f => true));
            Assert.IsFalse(AppPaths.IsPortable("  ", f => true));
        }

        [TestMethod]
        public void IsPortableIsFalseWithoutAFileCheck()
        {
            Assert.IsFalse(AppPaths.IsPortable(ExecutableDirectory, null));
        }

        [TestMethod]
        public void IsPortableCanBeDecidedFromTheMarkerState()
        {
            Assert.IsTrue(AppPaths.IsPortable(ExecutableDirectory, true));
            Assert.IsFalse(AppPaths.IsPortable(ExecutableDirectory, false));
            Assert.IsFalse(AppPaths.IsPortable(null, true));
        }

        [TestMethod]
        public void ResolveKeepsPerUserDirectoriesWhenNotPortable()
        {
            var paths = AppPaths.Resolve(ExecutableDirectory, f => false, ConfigDirectory, LogDirectory);

            Assert.IsFalse(paths.IsPortable);
            Assert.AreEqual(ConfigDirectory, paths.ConfigDirectory);
            Assert.AreEqual(LogDirectory, paths.LogDirectory);
        }

        [TestMethod]
        public void ResolveUsesTheExecutableDirectoryWhenPortable()
        {
            var paths = AppPaths.Resolve(ExecutableDirectory, f => true, ConfigDirectory, LogDirectory);

            Assert.IsTrue(paths.IsPortable);
            Assert.AreEqual(Path.Combine(ExecutableDirectory, "Config"), paths.ConfigDirectory);
            Assert.AreEqual(Path.Combine(ExecutableDirectory, "Logs"), paths.LogDirectory);
        }

        [TestMethod]
        public void ResolveKeepsAPortableConfigNextToTheExecutable()
        {
            const string directory = @"C:\Portable\Tricycle";

            var paths = AppPaths.Resolve(directory, f => true, ConfigDirectory, LogDirectory);

            StringAssert.StartsWith(paths.ConfigDirectory, directory);
            StringAssert.StartsWith(paths.LogDirectory, directory);
        }

        [TestMethod]
        public void ResolveDoesNotDuplicateATrailingSeparator()
        {
            string directory = @"C:\Portable\Tricycle" + Path.DirectorySeparatorChar;

            var paths = AppPaths.Resolve(directory, f => true, ConfigDirectory, LogDirectory);

            Assert.AreEqual(Path.Combine(directory, "Config"), paths.ConfigDirectory);
        }
    }
}
