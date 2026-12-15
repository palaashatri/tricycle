using System;
using System.Collections.Generic;
using System.Globalization;

namespace Tricycle.Disc
{
    internal sealed class VtsIfoInfo
    {
        public TimeSpan? Duration { get; set; }
        public IReadOnlyList<Chapter> Chapters { get; set; }
    }

    /// <summary>
    /// Parses the subset of a DVD <c>VTS_NN_0.IFO</c> needed for duration and
    /// chapters: the first PGC of the VTS_PGCIT, its program map and the cell
    /// playback times.
    /// </summary>
    internal static class VtsIfoParser
    {
        private const int IfoSectorSize = 2048;

        /// <summary>
        /// <c>vts_pgcit</c> sector pointer inside the VTSI management table.
        /// </summary>
        private const int VtsPgcitSectorOffset = 0xCC;

        /// <summary>
        /// Size of a <c>pgc_t</c> up to its trailing offset fields.
        /// </summary>
        private const int PgcSize = 236;

        /// <summary>
        /// Size of a <c>cell_playback_t</c>.
        /// </summary>
        private const int CellPlaybackSize = 24;

        private const int MaxProgramsOrCells = 99;

        private static readonly byte[] Signature = {
            (byte)'D', (byte)'V', (byte)'D', (byte)'V', (byte)'I', (byte)'D', (byte)'E',
            (byte)'O', (byte)'-', (byte)'V', (byte)'T', (byte)'S'
        };

        /// <summary>
        /// Parses the IFO. Returns <c>null</c> when the data is not a valid
        /// <c>VTS_NN_0.IFO</c>.
        /// </summary>
        public static VtsIfoInfo Parse(byte[] data)
        {
            if (data == null || data.Length < IfoSectorSize || !HasSignature(data))
            {
                return null;
            }

            uint sector;
            if (!TryReadUInt32(data, VtsPgcitSectorOffset, out sector))
            {
                return null;
            }

            var pgcit = (long)sector * IfoSectorSize;

            ushort pgciCount;
            if (!TryReadUInt16(data, pgcit, out pgciCount))
            {
                return null;
            }

            if (pgciCount == 0 || pgciCount > MaxProgramsOrCells)
            {
                return null;
            }

            // First search pointer: pgc_start_byte is a byte offset from the PGCIT.
            uint pgcStartByte;
            if (!TryReadUInt32(data, pgcit + 8 + 4, out pgcStartByte))
            {
                return null;
            }

            var pgc = pgcit + pgcStartByte;
            if (pgc + PgcSize > data.Length)
            {
                return null;
            }

            int programs = data[pgc + 2];
            int cells = data[pgc + 3];
            if (programs == 0 || cells == 0 ||
                programs > MaxProgramsOrCells || cells > MaxProgramsOrCells)
            {
                return null;
            }

            var playbackTime = DvdTimeToDuration(data, pgc + 4);

            ushort programMapOffset;
            ushort cellPlaybackOffset;
            if (!TryReadUInt16(data, pgc + 230, out programMapOffset) ||
                !TryReadUInt16(data, pgc + 232, out cellPlaybackOffset))
            {
                return null;
            }

            var programMap = pgc + programMapOffset;
            if (programMap + programs > data.Length)
            {
                return null;
            }

            var cellPlayback = pgc + cellPlaybackOffset;

            // Start time of every cell, plus the summed duration.
            var cellStarts = new List<TimeSpan>(cells);
            var elapsed = TimeSpan.Zero;

            for (var index = 0; index < cells; index++)
            {
                cellStarts.Add(elapsed);

                var cell = cellPlayback + index * CellPlaybackSize;
                if (cell + CellPlaybackSize > data.Length)
                {
                    return null;
                }

                if (CellCountsTowardsDuration(data, cell))
                {
                    var cellTime = DvdTimeToDuration(data, cell + 4);
                    if (cellTime.HasValue)
                    {
                        elapsed += cellTime.Value;
                    }
                }
            }

            TimeSpan? duration = null;
            if (playbackTime.HasValue && playbackTime.Value != TimeSpan.Zero)
            {
                duration = playbackTime;
            }
            else if (elapsed != TimeSpan.Zero)
            {
                duration = elapsed;
            }

            var chapters = new List<Chapter>(programs);

            for (var program = 0; program < programs; program++)
            {
                int cellNumber = data[programMap + program];
                if (cellNumber == 0 || cellNumber > cells)
                {
                    return null;
                }

                chapters.Add(new Chapter(
                    cellStarts[cellNumber - 1],
                    "Chapter " + (program + 1).ToString(CultureInfo.InvariantCulture)));
            }

            return new VtsIfoInfo { Duration = duration, Chapters = chapters };
        }

        /// <summary>
        /// Angle-block cells share one stretch of time; only the first cell of
        /// a block counts. Bit layout follows the on-disc (big-endian)
        /// definition: <c>block_mode</c> is the top two bits of the first byte,
        /// <c>block_type</c> the next two.
        /// </summary>
        private static bool CellCountsTowardsDuration(byte[] data, long cell)
        {
            const int BlockTypeAngle = 1;
            const int BlockModeFirstCell = 1;

            var blockMode = (data[cell] >> 6) & 0x3;
            var blockType = (data[cell] >> 4) & 0x3;

            return blockType != BlockTypeAngle || blockMode == BlockModeFirstCell;
        }

        /// <summary>
        /// Decodes a <c>dvd_time_t</c> (<c>hour</c>, <c>minute</c>,
        /// <c>second</c>, <c>frame_u</c>, all BCD).
        /// </summary>
        private static TimeSpan? DvdTimeToDuration(byte[] data, long offset)
        {
            if (offset < 0 || offset + 4 > data.Length)
            {
                return null;
            }

            var hour = Bcd(data[offset]);
            var minute = Bcd(data[offset + 1]);
            var second = Bcd(data[offset + 2]);

            if (!hour.HasValue || !minute.HasValue || !second.HasValue)
            {
                return null;
            }

            double frameRate;
            var frameByte = data[offset + 3];

            switch (frameByte & 0xC0)
            {
                case 0x40:
                    frameRate = 25.0;
                    break;
                case 0xC0:
                    frameRate = 30.0;
                    break;
                default:
                    frameRate = 0.0;
                    break;
            }

            var frames = Bcd((byte)(frameByte & 0x3F)) ?? 0;

            double seconds = hour.Value * 3600 + minute.Value * 60 + second.Value;
            if (frameRate > 0.0)
            {
                seconds += frames / frameRate;
            }

            return TimeSpan.FromSeconds(seconds);
        }

        /// <summary>
        /// Binary-coded decimal byte (<c>0x42</c> becomes 42).
        /// </summary>
        private static int? Bcd(byte value)
        {
            var high = value >> 4;
            var low = value & 0x0F;

            if (high > 9 || low > 9)
            {
                return null;
            }

            return high * 10 + low;
        }

        private static bool HasSignature(byte[] data)
        {
            if (data.Length < Signature.Length)
            {
                return false;
            }

            for (var index = 0; index < Signature.Length; index++)
            {
                if (data[index] != Signature[index])
                {
                    return false;
                }
            }

            return true;
        }

        private static bool TryReadUInt16(byte[] data, long offset, out ushort value)
        {
            value = 0;

            if (offset < 0 || offset + 2 > data.Length)
            {
                return false;
            }

            value = (ushort)((data[offset] << 8) | data[offset + 1]);
            return true;
        }

        private static bool TryReadUInt32(byte[] data, long offset, out uint value)
        {
            value = 0;

            if (offset < 0 || offset + 4 > data.Length)
            {
                return false;
            }

            value = ((uint)data[offset] << 24) |
                    ((uint)data[offset + 1] << 16) |
                    ((uint)data[offset + 2] << 8) |
                    data[offset + 3];
            return true;
        }
    }
}
