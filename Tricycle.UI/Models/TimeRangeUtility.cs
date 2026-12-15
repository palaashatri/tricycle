using System;
using System.Globalization;
using Tricycle.UI.Localization;

namespace Tricycle.UI.Models
{
    public static class TimeRangeUtility
    {
        public static bool TryParseTimestamp(string value, out TimeSpan? result)
        {
            result = null;

            if (string.IsNullOrWhiteSpace(value))
            {
                return true;
            }

            string[] parts = value.Trim().Split(':');

            if ((parts.Length < 2) || (parts.Length > 3))
            {
                return false;
            }

            double hours = 0;
            double minutes = 0;

            if (parts.Length == 3)
            {
                if (!TryParseWholeNumber(parts[0], out hours) || !TryParseWholeNumber(parts[1], out minutes))
                {
                    return false;
                }
            }
            else if (!TryParseWholeNumber(parts[0], out minutes))
            {
                return false;
            }

            if (!double.TryParse(parts[parts.Length - 1],
                                 NumberStyles.AllowDecimalPoint,
                                 CultureInfo.InvariantCulture,
                                 out var seconds))
            {
                return false;
            }

            if ((minutes >= 60) || (seconds >= 60))
            {
                return false;
            }

            result = TimeSpan.FromHours(hours) + TimeSpan.FromMinutes(minutes) + TimeSpan.FromSeconds(seconds);

            return true;
        }

        public static string Format(TimeSpan? value)
        {
            if (!value.HasValue)
            {
                return string.Empty;
            }

            var time = value.Value;
            string result = string.Format(CultureInfo.InvariantCulture,
                                          "{0:00}:{1:00}:{2:00}",
                                          (int)time.TotalHours,
                                          time.Minutes,
                                          time.Seconds);

            if (time.Milliseconds > 0)
            {
                result += string.Format(CultureInfo.InvariantCulture, ".{0:000}", time.Milliseconds);
            }

            return result;
        }

        public static string Validate(string startText,
                                      string endText,
                                      TimeSpan sourceDuration,
                                      out TimeSpan? start,
                                      out TimeSpan? end)
        {
            start = null;
            end = null;

            if (!TryParseTimestamp(startText, out start))
            {
                return Strings.Format("StartTimeInvalid", Strings.Get("TimeFormatHint"));
            }

            if (!TryParseTimestamp(endText, out end))
            {
                return Strings.Format("EndTimeInvalid", Strings.Get("TimeFormatHint"));
            }

            if (start.HasValue && (sourceDuration > TimeSpan.Zero) && (start.Value >= sourceDuration))
            {
                return Strings.Format("StartTimeExceedsDuration", Format(sourceDuration));
            }

            if (end.HasValue && (sourceDuration > TimeSpan.Zero) && (end.Value > sourceDuration))
            {
                return Strings.Format("EndTimeExceedsDuration", Format(sourceDuration));
            }

            if (end.HasValue && (end.Value <= TimeSpan.Zero))
            {
                return Strings.Get("EndTimeGreaterThanZero");
            }

            if (start.HasValue && end.HasValue && (end.Value <= start.Value))
            {
                return Strings.Get("EndTimeAfterStartTime");
            }

            return null;
        }

        static bool TryParseWholeNumber(string value, out double result)
        {
            return double.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out result);
        }
    }
}
