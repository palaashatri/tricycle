using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Tricycle.Disc
{
    internal sealed class MplsPlayItem
    {
        public string ClipId { get; set; }
        public uint InTime { get; set; }
        public uint OutTime { get; set; }
    }

    internal sealed class MplsMark
    {
        public byte MarkType { get; set; }
        public uint Time { get; set; }
    }

    internal sealed class MplsPlaylist
    {
        public IList<MplsPlayItem> PlayItems { get; }
        public IList<MplsMark> Marks { get; }

        public MplsPlaylist(IList<MplsPlayItem> playItems, IList<MplsMark> marks)
        {
            PlayItems = playItems ?? throw new ArgumentNullException(nameof(playItems));
            Marks = marks ?? throw new ArgumentNullException(nameof(marks));
        }

        /// <summary>
        /// Sum of the play item durations.
        /// </summary>
        public TimeSpan Duration
        {
            get
            {
                ulong ticks = 0;

                foreach (var item in PlayItems)
                {
                    ticks += item.OutTime >= item.InTime
                        ? (ulong)(item.OutTime - item.InTime)
                        : 0UL;
                }

                return MplsParser.TicksToDuration(ticks);
            }
        }

        /// <summary>
        /// Chapter marks (mark type 1) in file order.
        /// </summary>
        public IReadOnlyList<Chapter> Chapters
        {
            get
            {
                var chapters = new List<Chapter>();

                foreach (var mark in Marks)
                {
                    if (mark.MarkType != MplsParser.ChapterMarkType)
                    {
                        continue;
                    }

                    chapters.Add(new Chapter(
                        MplsParser.TicksToDuration(mark.Time),
                        "Chapter " + (chapters.Count + 1).ToString(CultureInfo.InvariantCulture)));
                }

                return chapters;
            }
        }
    }

    /// <summary>
    /// Parses the subset of a Blu-ray MPLS playlist needed for titles and
    /// chapters. The format is big-endian.
    /// </summary>
    internal static class MplsParser
    {
        /// <summary>
        /// Blu-ray timestamps (playlist and marks) use 45 kHz ticks.
        /// </summary>
        public const ulong TicksPerSecond = 45000;

        /// <summary>
        /// Mark type of a chapter entry.
        /// </summary>
        public const byte ChapterMarkType = 1;

        /// <summary>
        /// Defensive upper bound for a single playlist's item/mark count.
        /// </summary>
        private const int MaxEntries = 4096;

        private static readonly byte[] Magic = { (byte)'M', (byte)'P', (byte)'L', (byte)'S' };

        public static bool TryParse(byte[] data, out MplsPlaylist playlist)
        {
            playlist = null;

            if (data == null)
            {
                return false;
            }

            try
            {
                playlist = Parse(data);
                return playlist != null;
            }
            catch (FormatException)
            {
                playlist = null;
                return false;
            }
        }

        public static TimeSpan TicksToDuration(ulong ticks)
        {
            return TimeSpan.FromSeconds((double)ticks / TicksPerSecond);
        }

        private static MplsPlaylist Parse(byte[] data)
        {
            var reader = new ByteReader(data);

            if (!HasMagic(reader.ReadBytes(4)))
            {
                return null;
            }

            reader.Skip(4); // version
            var playlistPosition = reader.ReadUInt32();
            var markPosition = reader.ReadUInt32();
            reader.Skip(4); // extension data position

            var playItems = ParsePlayItems(reader, playlistPosition);
            if (playItems == null)
            {
                return null;
            }

            // A broken mark section costs the chapters, never the title.
            IList<MplsMark> marks;
            try
            {
                marks = ParseMarks(reader, markPosition) ?? new List<MplsMark>();
            }
            catch (FormatException)
            {
                marks = new List<MplsMark>();
            }

            return new MplsPlaylist(playItems, marks);
        }

        private static List<MplsPlayItem> ParsePlayItems(ByteReader reader, uint playlistPosition)
        {
            reader.Seek(playlistPosition);
            reader.ReadUInt32(); // section length
            reader.Skip(2); // reserved
            var count = reader.ReadUInt16();
            reader.Skip(2); // sub-path count

            if (count > MaxEntries)
            {
                return null;
            }

            var items = new List<MplsPlayItem>(count);

            for (var index = 0; index < count; index++)
            {
                var length = reader.ReadUInt16();
                var start = reader.Position;

                var clipId = Encoding.UTF8.GetString(reader.ReadBytes(5)).Trim();
                reader.Skip(4); // codec id ("M2TS")
                reader.Skip(2); // 11 reserved bits, multi-angle flag, connection condition
                reader.Skip(1); // STC id
                var inTime = reader.ReadUInt32();
                var outTime = reader.ReadUInt32();

                // Skip whatever else the play item carries (UO mask, STN table...).
                reader.Seek((long)start + length);

                if (clipId.Length == 0)
                {
                    return null;
                }

                items.Add(new MplsPlayItem
                {
                    ClipId = clipId,
                    InTime = inTime,
                    OutTime = outTime
                });
            }

            return items;
        }

        private static List<MplsMark> ParseMarks(ByteReader reader, uint markPosition)
        {
            if (markPosition == 0)
            {
                return new List<MplsMark>();
            }

            reader.Seek(markPosition);
            reader.ReadUInt32(); // section length
            var count = reader.ReadUInt16();

            if (count > MaxEntries)
            {
                return null;
            }

            var marks = new List<MplsMark>(count);

            for (var index = 0; index < count; index++)
            {
                reader.ReadByte(); // reserved
                var markType = reader.ReadByte();
                reader.ReadUInt16(); // play item reference
                var time = reader.ReadUInt32();
                reader.ReadUInt16(); // elementary stream pid
                reader.ReadUInt32(); // duration

                marks.Add(new MplsMark { MarkType = markType, Time = time });
            }

            return marks;
        }

        private static bool HasMagic(byte[] bytes)
        {
            for (var index = 0; index < Magic.Length; index++)
            {
                if (bytes[index] != Magic[index])
                {
                    return false;
                }
            }

            return true;
        }
    }
}
