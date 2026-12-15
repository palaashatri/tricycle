using System;
using System.Collections.Generic;
using Tricycle.Disc;

namespace Tricycle.UI
{
    /// <summary>
    /// Provides the disc structure of a DVD or Blu-ray folder to the UI.
    /// </summary>
    public interface IDiscTitleProvider
    {
        /// <summary>
        /// Detects whether <paramref name="path"/> is a disc root.
        /// </summary>
        /// <returns>The detected disc kind, or null when it is not a disc.</returns>
        DiscKind? Detect(string path);

        /// <summary>
        /// Enumerates the titles of a disc root.
        /// </summary>
        IReadOnlyList<DiscTitle> EnumerateTitles(string path);
    }

    /// <summary>
    /// Wraps <see cref="DiscKindDetector"/> and <see cref="DiscTitleReader"/> so the
    /// view model can be tested without a real disc.
    /// </summary>
    public class DiscTitleProvider : IDiscTitleProvider
    {
        public DiscKind? Detect(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return null;
            }

            return DiscKindDetector.Detect(path);
        }

        public IReadOnlyList<DiscTitle> EnumerateTitles(string path)
        {
            return DiscTitleReader.EnumerateTitles(path);
        }
    }
}
