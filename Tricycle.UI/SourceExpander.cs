using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Abstractions;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Tricycle.UI
{
    /// <summary>
    /// Expands a file, folder or glob pattern into the media files it contains.
    /// Folders are scanned recursively and wildcards (<c>*</c>, <c>?</c> and
    /// <c>**</c>) are matched against the path relative to the pattern's literal
    /// prefix. Results are filtered by media extension and sorted so the order is
    /// deterministic.
    /// </summary>
    public static class SourceExpander
    {
        static readonly char[] DirectorySeparators = { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar };

        /// <summary>
        /// The video file extensions accepted as sources (with a leading dot).
        /// </summary>
        public static readonly IReadOnlyList<string> MediaExtensions = new[]
        {
            ".mkv", ".mp4", ".m4v", ".mov", ".avi", ".webm", ".ts", ".m2ts",
            ".vob", ".wmv", ".flv", ".mpg", ".mpeg"
        };

        /// <summary>
        /// Determines whether a path has a media file extension.
        /// </summary>
        public static bool IsMediaFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return false;
            }

            string extension = Path.GetExtension(path);

            return MediaExtensions.Any(e => string.Equals(e, extension, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Determines whether a path contains glob wildcards.
        /// </summary>
        public static bool IsPattern(string source)
        {
            return (source != null) && (source.IndexOf('*') >= 0 || source.IndexOf('?') >= 0);
        }

        /// <summary>
        /// Trims whitespace and a matching pair of surrounding quotes.
        /// </summary>
        public static string Normalize(string source)
        {
            if (source == null)
            {
                return null;
            }

            string result = source.Trim();

            if ((result.Length >= 2) &&
                ((result[0] == '"' && result[result.Length - 1] == '"') ||
                 (result[0] == '\'' && result[result.Length - 1] == '\'')))
            {
                result = result.Substring(1, result.Length - 2).Trim();
            }

            return result;
        }

        /// <summary>
        /// Expands a file, folder or glob pattern into media files.
        /// </summary>
        /// <param name="source">A file name, a folder or a glob pattern.</param>
        /// <param name="fileSystem">The file system to read.</param>
        /// <returns>
        /// The matching files in a deterministic order, or an empty list when the
        /// source does not exist or contains no media files.
        /// </returns>
        public static IList<string> Expand(string source, IFileSystem fileSystem)
        {
            var result = new List<string>();

            source = Normalize(source);

            if (string.IsNullOrEmpty(source) || (fileSystem == null))
            {
                return result;
            }

            try
            {
                if (IsPattern(source))
                {
                    ExpandPattern(source, result, fileSystem);
                }
                else if (fileSystem.Directory.Exists(source))
                {
                    CollectFiles(source, result, fileSystem);

                    result = result.Where(IsMediaFile).ToList();
                }
                else if (fileSystem.File.Exists(source))
                {
                    // An explicitly chosen file is accepted as-is.
                    result.Add(source);
                }
            }
            catch (Exception ex) when (IsFileSystemError(ex))
            {
                // Unreadable paths simply expand to nothing.
            }

            return Sort(result);
        }

        static void ExpandPattern(string pattern, IList<string> result, IFileSystem fileSystem)
        {
            string root = GetPatternRoot(pattern, fileSystem);
            string relativePattern = GetRelativePattern(pattern, root);

            if (string.IsNullOrEmpty(root) || !fileSystem.Directory.Exists(root))
            {
                return;
            }

            var files = new List<string>();

            CollectFiles(root, files, fileSystem);

            var regex = GlobToRegex(relativePattern);

            foreach (var file in files)
            {
                if (!IsMediaFile(file))
                {
                    continue;
                }

                string relative = GetRelativePath(root, file).Replace('\\', '/');

                if (regex.IsMatch(relative))
                {
                    result.Add(file);
                }
            }
        }

        /// <summary>
        /// Gets the longest literal directory prefix of a pattern.
        /// </summary>
        public static string GetPatternRoot(string pattern, IFileSystem fileSystem)
        {
            pattern = Normalize(pattern);

            if (string.IsNullOrEmpty(pattern))
            {
                return null;
            }

            int wildcardIndex = pattern.IndexOfAny(new[] { '*', '?' });

            if (wildcardIndex < 0)
            {
                return pattern;
            }

            int separatorIndex = pattern.LastIndexOfAny(DirectorySeparators, wildcardIndex);

            if (separatorIndex < 0)
            {
                // A relative pattern such as "*.mkv" is rooted at the current directory.
                return fileSystem?.Directory.GetCurrentDirectory();
            }

            string root = pattern.Substring(0, separatorIndex);

            // Keep a drive or UNC root ("C:\", "\\server\share\") intact.
            string pathRoot = Path.GetPathRoot(pattern);

            if (!string.IsNullOrEmpty(pathRoot) && (root.Length < pathRoot.Length))
            {
                root = pathRoot;
            }

            return root;
        }

        static string GetRelativePattern(string pattern, string root)
        {
            int wildcardIndex = pattern.IndexOfAny(new[] { '*', '?' });

            if (wildcardIndex < 0)
            {
                return Path.GetFileName(pattern);
            }

            int separatorIndex = pattern.LastIndexOfAny(DirectorySeparators, wildcardIndex);
            string result = separatorIndex < 0 ? pattern : pattern.Substring(separatorIndex + 1);

            return result.Replace('\\', '/');
        }

        static string GetRelativePath(string root, string file)
        {
            string normalizedRoot = root;

            if (normalizedRoot.Length > 1)
            {
                normalizedRoot = normalizedRoot.TrimEnd(DirectorySeparators);
            }

            string result = file;

            if (result.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
            {
                result = result.Substring(normalizedRoot.Length);
            }

            return result.TrimStart(DirectorySeparators);
        }

        static void CollectFiles(string directory, IList<string> files, IFileSystem fileSystem)
        {
            try
            {
                foreach (var file in fileSystem.Directory.GetFiles(directory))
                {
                    files.Add(file);
                }

                foreach (var child in fileSystem.Directory.GetDirectories(directory))
                {
                    CollectFiles(child, files, fileSystem);
                }
            }
            catch (Exception ex) when (IsFileSystemError(ex))
            {
                // Skip folders that cannot be read.
            }
        }

        static Regex GlobToRegex(string pattern)
        {
            var builder = new StringBuilder("^");

            for (int i = 0; i < pattern.Length; i++)
            {
                char c = pattern[i];

                switch (c)
                {
                    case '*':
                        if ((i + 1 < pattern.Length) && (pattern[i + 1] == '*'))
                        {
                            i++;

                            if ((i + 1 < pattern.Length) && (pattern[i + 1] == '/'))
                            {
                                i++;
                                builder.Append("(?:.*/)?");
                            }
                            else
                            {
                                builder.Append(".*");
                            }
                        }
                        else
                        {
                            builder.Append("[^/]*");
                        }
                        break;
                    case '?':
                        builder.Append("[^/]");
                        break;
                    default:
                        builder.Append(Regex.Escape(c.ToString()));
                        break;
                }
            }

            builder.Append('$');

            return new Regex(builder.ToString(), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        static IList<string> Sort(IEnumerable<string> files)
        {
            return files.Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                        .ThenBy(f => f, StringComparer.Ordinal)
                        .ToList();
        }

        static bool IsFileSystemError(Exception ex)
        {
            return ex is IOException ||
                   ex is UnauthorizedAccessException ||
                   ex is ArgumentException ||
                   ex is NotSupportedException ||
                   ex is System.Security.SecurityException;
        }
    }
}
