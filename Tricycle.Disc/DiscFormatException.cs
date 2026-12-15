using System;

namespace Tricycle.Disc
{
    /// <summary>
    /// The folder is not a DVD or Blu-ray structure, or its metadata is invalid.
    /// </summary>
    public sealed class DiscFormatException : Exception
    {
        /// <summary>
        /// The folder or file that could not be interpreted as a disc.
        /// </summary>
        public string Path { get; }

        public DiscFormatException(string path)
            : base("not a DVD or Blu-ray disc: " + path)
        {
            Path = path;
        }

        public DiscFormatException(string path, string reason)
            : base("could not parse disc metadata in " + path + ": " + reason)
        {
            Path = path;
        }
    }
}
