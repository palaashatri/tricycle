using System;
using System.IO;

namespace Tricycle.UI
{
    /// <summary>
    /// The directories an app instance uses for its configuration and logs.
    /// </summary>
    public sealed class AppPathSet
    {
        public AppPathSet(bool isPortable, string configDirectory, string logDirectory)
        {
            IsPortable = isPortable;
            ConfigDirectory = configDirectory;
            LogDirectory = logDirectory;
        }

        /// <summary>
        /// Gets a value indicating whether portable mode is active.
        /// </summary>
        public bool IsPortable { get; }

        /// <summary>
        /// Gets the directory holding the config, templates and last-used settings.
        /// </summary>
        public string ConfigDirectory { get; }

        /// <summary>
        /// Gets the directory holding the trace logs.
        /// </summary>
        public string LogDirectory { get; }
    }

    /// <summary>
    /// Resolves where Tricycle stores its data.
    /// Portable mode is enabled by a marker file next to the executable; it keeps
    /// everything beside the executable instead of in per-user folders.
    /// </summary>
    public static class AppPaths
    {
        /// <summary>
        /// The marker file that enables portable mode.
        /// </summary>
        public const string PortableMarkerFileName = "tricycle.portable";

        /// <summary>
        /// The folder (inside the executable directory) for portable config data.
        /// </summary>
        public const string PortableConfigDirectoryName = "Config";

        /// <summary>
        /// The folder (inside the executable directory) for portable logs.
        /// </summary>
        public const string PortableLogDirectoryName = "Logs";

        /// <summary>
        /// Determines whether portable mode is active for a known marker state.
        /// </summary>
        public static bool IsPortable(string executableDirectory, bool markerExists)
        {
            return markerExists && !string.IsNullOrWhiteSpace(executableDirectory);
        }

        /// <summary>
        /// Determines whether the portable marker exists next to the executable.
        /// </summary>
        public static bool IsPortable(string executableDirectory, Func<string, bool> fileExists)
        {
            if (string.IsNullOrWhiteSpace(executableDirectory) || (fileExists == null))
            {
                return false;
            }

            return IsPortable(executableDirectory,
                              fileExists(Path.Combine(executableDirectory, PortableMarkerFileName)));
        }

        /// <summary>
        /// Resolves the config and log directories for this app instance.
        /// </summary>
        /// <param name="executableDirectory">The directory containing the executable.</param>
        /// <param name="fileExists">Determines whether a file exists.</param>
        /// <param name="perUserConfigDirectory">The config directory used when portable mode is off.</param>
        /// <param name="perUserLogDirectory">The log directory used when portable mode is off.</param>
        public static AppPathSet Resolve(string executableDirectory,
                                         Func<string, bool> fileExists,
                                         string perUserConfigDirectory,
                                         string perUserLogDirectory)
        {
            bool isPortable = IsPortable(executableDirectory, fileExists);

            if (!isPortable)
            {
                return new AppPathSet(false, perUserConfigDirectory, perUserLogDirectory);
            }

            return new AppPathSet(true,
                                  Path.Combine(executableDirectory, PortableConfigDirectoryName),
                                  Path.Combine(executableDirectory, PortableLogDirectoryName));
        }
    }
}
