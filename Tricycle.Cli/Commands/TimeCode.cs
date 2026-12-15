using System;
using System.Globalization;

namespace Tricycle.Cli.Commands
{
    /// <summary>
    /// Parses and formats ffmpeg-style time codes such as <c>HH:MM:SS</c>, <c>MM:SS</c>
    /// and plain seconds, optionally with a fractional part.
    /// </summary>
    public static class TimeCode
    {
        public static bool TryParse(string value, out TimeSpan result)
        {
            result = TimeSpan.Zero;

            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            string[] parts = value.Trim().Split(':');

            if (parts.Length == 0 || parts.Length > 3)
            {
                return false;
            }

            double seconds = 0;

            for (int i = 0; i < parts.Length; i++)
            {
                if (!double.TryParse(parts[i].Trim(),
                                     NumberStyles.Float,
                                     CultureInfo.InvariantCulture,
                                     out double number))
                {
                    return false;
                }

                if (double.IsNaN(number) || double.IsInfinity(number) || number < 0)
                {
                    return false;
                }

                // Minutes and seconds must be below 60 when a larger unit precedes
                // them, so "1:75" is rejected instead of silently becoming 135s.
                if (i > 0 && number >= 60)
                {
                    return false;
                }

                seconds = seconds * 60 + number;
            }

            if (double.IsInfinity(seconds) || seconds > TimeSpan.MaxValue.TotalSeconds)
            {
                return false;
            }

            result = TimeSpan.FromSeconds(seconds);

            return true;
        }

        /// <summary>
        /// Formats a duration as <c>HH:MM:SS.mmm</c>, keeping hours above 24.
        /// </summary>
        public static string Format(TimeSpan value)
        {
            if (value < TimeSpan.Zero)
            {
                value = TimeSpan.Zero;
            }

            return string.Format(CultureInfo.InvariantCulture,
                                 "{0:00}:{1:00}:{2:00}.{3:000}",
                                 (long)value.TotalHours,
                                 value.Minutes,
                                 value.Seconds,
                                 value.Milliseconds);
        }
    }
}
