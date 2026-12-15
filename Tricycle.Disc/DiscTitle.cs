using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Tricycle.Disc
{
    /// <summary>
    /// One playable title on a disc, with the stream files that make it up.
    /// </summary>
    public sealed class DiscTitle : IEquatable<DiscTitle>
    {
        private static readonly IReadOnlyList<Chapter> NoChapters =
            new ReadOnlyCollection<Chapter>(new Chapter[0]);

        /// <summary>
        /// Stable identifier: the Blu-ray playlist stem (for example
        /// <c>00001</c>) or the two-digit DVD title-set number (for example
        /// <c>01</c>).
        /// </summary>
        public string Id { get; }

        /// <summary>
        /// Display name (for example <c>Blu-ray title 1</c>).
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Title stream files in playback order.
        /// </summary>
        public IReadOnlyList<string> Files { get; }

        /// <summary>
        /// Total duration, when the disc metadata provides one.
        /// </summary>
        public TimeSpan? Duration { get; }

        /// <summary>
        /// Chapter markers in playback order.
        /// </summary>
        public IReadOnlyList<Chapter> Chapters { get; }

        public DiscTitle(
            string id,
            string name,
            IReadOnlyList<string> files,
            TimeSpan? duration,
            IReadOnlyList<Chapter> chapters)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Files = Copy(files ?? throw new ArgumentNullException(nameof(files)));
            Duration = duration;
            Chapters = chapters == null ? NoChapters : Copy(chapters);
        }

        private static IReadOnlyList<T> Copy<T>(IReadOnlyList<T> items)
        {
            var copy = new T[items.Count];
            for (var index = 0; index < items.Count; index++)
            {
                copy[index] = items[index];
            }

            return new ReadOnlyCollection<T>(copy);
        }

        public bool Equals(DiscTitle other)
        {
            if (ReferenceEquals(other, null))
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return string.Equals(Id, other.Id, StringComparison.Ordinal) &&
                   string.Equals(Name, other.Name, StringComparison.Ordinal) &&
                   Duration == other.Duration &&
                   SequenceEqual(Files, other.Files) &&
                   SequenceEqual(Chapters, other.Chapters);
        }

        private static bool SequenceEqual<T>(IReadOnlyList<T> left, IReadOnlyList<T> right)
        {
            if (left.Count != right.Count)
            {
                return false;
            }

            var comparer = EqualityComparer<T>.Default;
            for (var index = 0; index < left.Count; index++)
            {
                if (!comparer.Equals(left[index], right[index]))
                {
                    return false;
                }
            }

            return true;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as DiscTitle);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = Id.GetHashCode();
                hash = (hash * 397) ^ Name.GetHashCode();
                hash = (hash * 397) ^ Duration.GetHashCode();
                hash = (hash * 397) ^ Files.Count;
                hash = (hash * 397) ^ Chapters.Count;
                return hash;
            }
        }

        public override string ToString()
        {
            return Name + " (" + Id + ")";
        }
    }
}
