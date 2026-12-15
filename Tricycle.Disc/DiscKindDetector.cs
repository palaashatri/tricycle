using System;
using System.IO;

namespace Tricycle.Disc
{
    /// <summary>
    /// Detects whether a folder contains a DVD or Blu-ray disc structure.
    /// </summary>
    public static class DiscKindDetector
    {
        /// <summary>
        /// Detects a disc structure at <paramref name="path"/>.
        /// </summary>
        /// <remarks>
        /// <paramref name="path"/> may be the disc root (containing
        /// <c>VIDEO_TS</c>/<c>BDMV</c>) or the <c>VIDEO_TS</c>/<c>BDMV</c>
        /// directory itself. A DVD structure wins when both are present.
        /// </remarks>
        /// <returns>The detected kind, or <c>null</c> when the folder is neither.</returns>
        public static DiscKind? Detect(string path)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            if (Directory.Exists(Path.Combine(path, "VIDEO_TS")) || IsNamed(path, "VIDEO_TS"))
            {
                return DiscKind.Dvd;
            }

            if (Directory.Exists(Path.Combine(path, "BDMV")) || IsNamed(path, "BDMV"))
            {
                return DiscKind.BluRay;
            }

            return null;
        }

        internal static bool IsNamed(string path, string name)
        {
            return string.Equals(GetFileName(path), name, StringComparison.OrdinalIgnoreCase);
        }

        internal static string GetFileName(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return string.Empty;
            }

            // Path.GetFileName returns an empty string for a trailing
            // separator, while a disc folder may legitimately be passed as
            // "D:\BDMV\". Trim first so both spellings are detected.
            var trimmed = path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return Path.GetFileName(trimmed);
        }
    }
}
