using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Tricycle.Disc
{
    /// <summary>
    /// Enumerates the titles and chapters of a DVD or Blu-ray folder.
    /// </summary>
    public static class DiscTitleReader
    {
        /// <summary>
        /// Enumerates the titles of a DVD or Blu-ray folder.
        /// </summary>
        /// <param name="discRoot">
        /// The disc root (containing <c>VIDEO_TS</c>/<c>BDMV</c>) or the
        /// <c>VIDEO_TS</c>/<c>BDMV</c> directory itself.
        /// </param>
        /// <exception cref="DiscFormatException">
        /// The folder is neither a DVD nor a Blu-ray structure.
        /// </exception>
        public static IReadOnlyList<DiscTitle> EnumerateTitles(string discRoot)
        {
            if (discRoot == null)
            {
                throw new ArgumentNullException(nameof(discRoot));
            }

            switch (DiscKindDetector.Detect(discRoot))
            {
                case DiscKind.BluRay:
                    return EnumerateBluRay(discRoot);
                case DiscKind.Dvd:
                    return EnumerateDvd(discRoot);
                default:
                    throw new DiscFormatException(discRoot);
            }
        }

        // ---------------------------------------------------------------
        // Blu-ray (MPLS)
        // ---------------------------------------------------------------

        private static IReadOnlyList<DiscTitle> EnumerateBluRay(string root)
        {
            var bdmv = DiscKindDetector.IsNamed(root, "BDMV")
                ? root
                : Path.Combine(root, "BDMV");
            var playlistDirectory = Path.Combine(bdmv, "PLAYLIST");
            var streamDirectory = Path.Combine(bdmv, "STREAM");

            var titles = new List<DiscTitle>();

            if (!Directory.Exists(playlistDirectory))
            {
                return titles;
            }

            var playlists = new List<string>();

            foreach (var file in Directory.GetFiles(playlistDirectory))
            {
                if (string.Equals(Path.GetExtension(file), ".mpls", StringComparison.OrdinalIgnoreCase))
                {
                    playlists.Add(file);
                }
            }

            playlists.Sort(StringComparer.Ordinal);

            foreach (var playlistPath in playlists)
            {
                byte[] data;

                // A broken playlist must never abort the whole disc scan.
                try
                {
                    data = File.ReadAllBytes(playlistPath);
                }
                catch (IOException)
                {
                    continue;
                }
                catch (UnauthorizedAccessException)
                {
                    continue;
                }

                MplsPlaylist parsed;
                if (!MplsParser.TryParse(data, out parsed) || parsed.PlayItems.Count == 0)
                {
                    continue;
                }

                var id = Path.GetFileNameWithoutExtension(playlistPath);
                var files = new List<string>();

                foreach (var item in parsed.PlayItems)
                {
                    var file = Path.Combine(streamDirectory, item.ClipId + ".m2ts");
                    if (!files.Contains(file))
                    {
                        files.Add(file);
                    }
                }

                titles.Add(new DiscTitle(
                    id,
                    "Blu-ray title " + DisplayNumber(id),
                    files,
                    parsed.Duration,
                    parsed.Chapters));
            }

            return titles;
        }

        /// <summary>
        /// <c>00001</c> becomes <c>1</c>; non-numeric ids are kept unchanged.
        /// </summary>
        private static string DisplayNumber(string id)
        {
            var trimmed = id.TrimStart('0');
            return trimmed.Length == 0 ? id : trimmed;
        }

        // ---------------------------------------------------------------
        // DVD (VTS IFO)
        // ---------------------------------------------------------------

        private static IReadOnlyList<DiscTitle> EnumerateDvd(string root)
        {
            var videoTs = DiscKindDetector.IsNamed(root, "VIDEO_TS")
                ? root
                : Path.Combine(root, "VIDEO_TS");

            var entries = ReadDirectoryLowercase(videoTs);

            var groups = new SortedDictionary<uint, List<KeyValuePair<uint, string>>>();

            foreach (var entry in entries)
            {
                uint titleSet;
                uint vobIndex;

                if (!TryParseVobName(entry.Key, out titleSet, out vobIndex) || vobIndex == 0)
                {
                    // VTS_NN_0.VOB is the menu, not a title.
                    continue;
                }

                List<KeyValuePair<uint, string>> vobs;
                if (!groups.TryGetValue(titleSet, out vobs))
                {
                    vobs = new List<KeyValuePair<uint, string>>();
                    groups.Add(titleSet, vobs);
                }

                vobs.Add(new KeyValuePair<uint, string>(vobIndex, entry.Value));
            }

            var titles = new List<DiscTitle>();

            foreach (var group in groups)
            {
                group.Value.Sort((left, right) => left.Key.CompareTo(right.Key));

                var files = new List<string>();
                foreach (var vob in group.Value)
                {
                    files.Add(vob.Value);
                }

                var ifoName = "vts_" + group.Key.ToString("00", CultureInfo.InvariantCulture) + "_0.ifo";
                VtsIfoInfo info = null;
                string ifoPath;

                if (entries.TryGetValue(ifoName, out ifoPath))
                {
                    try
                    {
                        info = VtsIfoParser.Parse(File.ReadAllBytes(ifoPath));
                    }
                    catch (IOException)
                    {
                        info = null;
                    }
                    catch (UnauthorizedAccessException)
                    {
                        info = null;
                    }
                }

                titles.Add(new DiscTitle(
                    group.Key.ToString("00", CultureInfo.InvariantCulture),
                    "DVD title " + group.Key.ToString(CultureInfo.InvariantCulture),
                    files,
                    info == null ? (TimeSpan?)null : info.Duration,
                    info == null ? (IReadOnlyList<Chapter>)new Chapter[0] : info.Chapters));
            }

            return titles;
        }

        /// <summary>
        /// <c>VTS_01_2.VOB</c> (case-insensitive) becomes <c>(1, 2)</c>.
        /// </summary>
        private static bool TryParseVobName(string name, out uint titleSet, out uint vobIndex)
        {
            titleSet = 0;
            vobIndex = 0;

            if (name == null)
            {
                return false;
            }

            var lower = name.ToLowerInvariant();
            const string prefix = "vts_";

            if (!lower.StartsWith(prefix, StringComparison.Ordinal))
            {
                return false;
            }

            var rest = lower.Substring(prefix.Length);
            var separator = rest.IndexOf('_');
            if (separator < 0)
            {
                return false;
            }

            var titlePart = rest.Substring(0, separator);
            var after = rest.Substring(separator + 1);
            var dot = after.LastIndexOf('.');
            if (dot < 0)
            {
                return false;
            }

            var indexPart = after.Substring(0, dot);
            var extension = after.Substring(dot + 1);

            if (!string.Equals(extension, "vob", StringComparison.Ordinal))
            {
                return false;
            }

            return TryParseDigits(titlePart, out titleSet) &&
                   TryParseDigits(indexPart, out vobIndex);
        }

        private static bool TryParseDigits(string text, out uint value)
        {
            return uint.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }

        private static Dictionary<string, string> ReadDirectoryLowercase(string directory)
        {
            var entries = new Dictionary<string, string>(StringComparer.Ordinal);
            var files = Directory.GetFiles(directory);
            Array.Sort(files, StringComparer.Ordinal);

            foreach (var file in files)
            {
                entries[Path.GetFileName(file).ToLowerInvariant()] = file;
            }

            return entries;
        }
    }
}
