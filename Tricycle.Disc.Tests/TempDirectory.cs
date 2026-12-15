using System;
using System.IO;
using System.Text;

namespace Tricycle.Disc.Tests
{
    /// <summary>
    /// A temporary folder that is deleted when disposed.
    /// </summary>
    internal sealed class TempDirectory : IDisposable
    {
        public string Root { get; }

        public TempDirectory()
        {
            Root = Path.Combine(
                Path.GetTempPath(),
                "tricycle-disc-tests",
                Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Root);
        }

        public string PathOf(params string[] parts)
        {
            var path = Root;

            foreach (var part in parts)
            {
                path = System.IO.Path.Combine(path, part);
            }

            return path;
        }

        public string CreateDirectory(params string[] parts)
        {
            var path = PathOf(parts);
            Directory.CreateDirectory(path);
            return path;
        }

        public string WriteFile(byte[] contents, params string[] parts)
        {
            var path = PathOf(parts);
            var directory = System.IO.Path.GetDirectoryName(path);

            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllBytes(path, contents);
            return path;
        }

        public string WriteText(string contents, params string[] parts)
        {
            return WriteFile(Encoding.UTF8.GetBytes(contents), parts);
        }

        public void Dispose()
        {
            try
            {
                if (Directory.Exists(Root))
                {
                    Directory.Delete(Root, true);
                }
            }
            catch (IOException)
            {
                // Best effort cleanup.
            }
            catch (UnauthorizedAccessException)
            {
                // Best effort cleanup.
            }
        }
    }
}
