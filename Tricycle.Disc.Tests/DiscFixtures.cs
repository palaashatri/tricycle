using System;
using System.Collections.Generic;
using System.Text;

namespace Tricycle.Disc.Tests
{
    /// <summary>
    /// Builds synthetic DVD/Blu-ray structures for the tests.
    /// </summary>
    internal static class DiscFixtures
    {
        public const byte ChapterMark = 1;

        public static TempDirectory CreateBluRayFixture(byte[] mpls = null)
        {
            var disc = new TempDirectory();
            disc.CreateDirectory("BDMV", "PLAYLIST");
            disc.CreateDirectory("BDMV", "STREAM");
            disc.WriteFile(new byte[] { 1 }, "BDMV", "STREAM", "00000.m2ts");
            disc.WriteFile(new byte[] { 2 }, "BDMV", "STREAM", "00002.m2ts");

            if (mpls != null)
            {
                disc.WriteFile(mpls, "BDMV", "PLAYLIST", "00001.mpls");
            }

            return disc;
        }

        public static TempDirectory CreateDvdFixture(byte[] ifo = null)
        {
            var disc = new TempDirectory();
            disc.CreateDirectory("VIDEO_TS");
            disc.WriteText("menu", "VIDEO_TS", "VTS_01_0.VOB");
            disc.WriteText("title 1 part 1", "VIDEO_TS", "VTS_01_1.VOB");
            disc.WriteText("title 1 part 2", "VIDEO_TS", "VTS_01_2.VOB");
            disc.WriteText("title 2", "VIDEO_TS", "VTS_02_1.VOB");
            disc.WriteText("title 2 part 3", "VIDEO_TS", "VTS_02_3.VOB");
            disc.WriteText("first play", "VIDEO_TS", "VIDEO_TS.VOB");
            disc.WriteText("junk", "VIDEO_TS", "notes.txt");

            if (ifo != null)
            {
                disc.WriteFile(ifo, "VIDEO_TS", "VTS_01_0.IFO");
            }

            return disc;
        }

        /// <summary>
        /// Builds a minimal MPLS playlist. Times are 45 kHz ticks.
        /// </summary>
        public static byte[] BuildMpls(
            (string ClipId, uint InTime, uint OutTime)[] playItems,
            (byte MarkType, uint Time)[] marks)
        {
            var playlist = new List<byte>();
            playlist.AddRange(new byte[] { 0, 0 });
            playlist.AddRange(UInt16((ushort)playItems.Length));
            playlist.AddRange(UInt16(0)); // sub-path count

            foreach (var item in playItems)
            {
                var itemBytes = new List<byte>();
                itemBytes.AddRange(Encoding.ASCII.GetBytes(item.ClipId));
                itemBytes.AddRange(Encoding.ASCII.GetBytes("M2TS"));
                itemBytes.AddRange(UInt16(0)); // 11 reserved bits + flags
                itemBytes.Add(0); // STC id
                itemBytes.AddRange(UInt32(item.InTime));
                itemBytes.AddRange(UInt32(item.OutTime));
                itemBytes.AddRange(new byte[8]); // UO mask
                itemBytes.Add(0); // random access flag + reserved
                itemBytes.Add(0); // still mode
                itemBytes.AddRange(UInt16(0)); // still time

                playlist.AddRange(UInt16((ushort)itemBytes.Count));
                playlist.AddRange(itemBytes);
            }

            var markSection = new List<byte>();
            markSection.AddRange(UInt16((ushort)marks.Length));

            foreach (var mark in marks)
            {
                markSection.Add(0); // reserved
                markSection.Add(mark.MarkType);
                markSection.AddRange(UInt16(0)); // play item reference
                markSection.AddRange(UInt32(mark.Time));
                markSection.AddRange(UInt16(0)); // elementary stream pid
                markSection.AddRange(UInt32(0)); // duration
            }

            const uint playlistPosition = 40;
            var markPosition = playlistPosition + 4 + (uint)playlist.Count;

            var data = new List<byte>();
            data.AddRange(Encoding.ASCII.GetBytes("MPLS0200"));
            data.AddRange(UInt32(playlistPosition));
            data.AddRange(UInt32(markPosition));
            data.AddRange(UInt32(0)); // extension data position
            data.AddRange(new byte[20]); // reserved
            data.AddRange(UInt32((uint)playlist.Count));
            data.AddRange(playlist);
            data.AddRange(UInt32((uint)markSection.Count));
            data.AddRange(markSection);

            return data.ToArray();
        }

        /// <summary>
        /// Builds a minimal <c>VTS_NN_0.IFO</c> with one PGC.
        /// </summary>
        public static byte[] BuildVtsIfo(
            byte[] programMap,
            TimeSpan[] cellTimes,
            TimeSpan pgcTime,
            bool angleBlock = false,
            byte pgcFrameByte = 0x40)
        {
            var data = new byte[2048 * 3];
            Encoding.ASCII.GetBytes("DVDVIDEO-VTS").CopyTo(data, 0);

            const int pgcit = 2048;
            WriteUInt32(data, 0xCC, 1); // VTS_PGCIT at sector 1
            WriteUInt16(data, pgcit, 1); // nr_of_pgci_srp

            var searchPointer = pgcit + 8;
            WriteUInt32(data, searchPointer + 4, 16); // pgc_start_byte

            var pgc = pgcit + 16;
            data[pgc + 2] = (byte)programMap.Length; // nr_of_programs
            data[pgc + 3] = (byte)cellTimes.Length; // nr_of_cells
            data[pgc + 4] = ToBcd((byte)pgcTime.Hours);
            data[pgc + 5] = ToBcd((byte)pgcTime.Minutes);
            data[pgc + 6] = ToBcd((byte)pgcTime.Seconds);
            data[pgc + 7] = pgcFrameByte;

            const int programMapOffset = 236;
            var cellPlaybackOffset = 236 + programMap.Length;
            WriteUInt16(data, pgc + 230, (ushort)programMapOffset);
            WriteUInt16(data, pgc + 232, (ushort)cellPlaybackOffset);
            Array.Copy(programMap, 0, data, pgc + programMapOffset, programMap.Length);

            var cells = pgc + cellPlaybackOffset;

            for (var index = 0; index < cellTimes.Length; index++)
            {
                var cell = cells + index * 24;

                if (angleBlock)
                {
                    // First cell of an angle block, then an in-block cell.
                    data[cell] = (byte)(index == 0 ? 0x50 : 0x90);
                }

                data[cell + 4] = ToBcd((byte)cellTimes[index].Hours);
                data[cell + 5] = ToBcd((byte)cellTimes[index].Minutes);
                data[cell + 6] = ToBcd((byte)cellTimes[index].Seconds);
                data[cell + 7] = 0x40; // 25 fps, frame 0
            }

            return data;
        }

        public static byte[] Truncate(byte[] data, int length)
        {
            var result = new byte[length];
            Array.Copy(data, result, length);
            return result;
        }

        private static byte ToBcd(byte value)
        {
            return (byte)((value / 10) << 4 | (value % 10));
        }

        private static byte[] UInt16(ushort value)
        {
            return new[] { (byte)(value >> 8), (byte)value };
        }

        private static byte[] UInt32(uint value)
        {
            return new[]
            {
                (byte)(value >> 24),
                (byte)(value >> 16),
                (byte)(value >> 8),
                (byte)value
            };
        }

        private static void WriteUInt16(byte[] data, int offset, ushort value)
        {
            data[offset] = (byte)(value >> 8);
            data[offset + 1] = (byte)value;
        }

        private static void WriteUInt32(byte[] data, int offset, uint value)
        {
            data[offset] = (byte)(value >> 24);
            data[offset + 1] = (byte)(value >> 16);
            data[offset + 2] = (byte)(value >> 8);
            data[offset + 3] = (byte)value;
        }
    }
}
