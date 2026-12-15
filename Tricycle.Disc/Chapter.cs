using System;

namespace Tricycle.Disc
{
    /// <summary>
    /// A chapter marker inside a disc title.
    /// </summary>
    public sealed class Chapter : IEquatable<Chapter>
    {
        /// <summary>
        /// The playback position at which the chapter starts.
        /// </summary>
        public TimeSpan Start { get; }

        /// <summary>
        /// The human readable chapter name (for example <c>Chapter 3</c>).
        /// </summary>
        public string Title { get; }

        public Chapter(TimeSpan start, string title)
        {
            Start = start;
            Title = title ?? throw new ArgumentNullException(nameof(title));
        }

        public bool Equals(Chapter other)
        {
            if (ReferenceEquals(other, null))
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return Start == other.Start &&
                   string.Equals(Title, other.Title, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as Chapter);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (Start.GetHashCode() * 397) ^ Title.GetHashCode();
            }
        }

        public override string ToString()
        {
            return Title + " @ " + Start;
        }
    }
}
