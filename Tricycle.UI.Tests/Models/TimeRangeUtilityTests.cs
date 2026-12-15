using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Tricycle.UI.Models;

namespace Tricycle.UI.Tests.Models
{
    [TestClass]
    public class TimeRangeUtilityTests
    {
        [TestMethod]
        public void TryParseTimestampReturnsNullForEmptyValue()
        {
            Assert.IsTrue(TimeRangeUtility.TryParseTimestamp(string.Empty, out var result));
            Assert.IsNull(result);

            Assert.IsTrue(TimeRangeUtility.TryParseTimestamp(null, out result));
            Assert.IsNull(result);

            Assert.IsTrue(TimeRangeUtility.TryParseTimestamp("  ", out result));
            Assert.IsNull(result);
        }

        [TestMethod]
        public void TryParseTimestampParsesMinutesAndSeconds()
        {
            Assert.IsTrue(TimeRangeUtility.TryParseTimestamp("01:30", out var result));
            Assert.AreEqual(TimeSpan.FromSeconds(90), result);
        }

        [TestMethod]
        public void TryParseTimestampParsesHoursMinutesAndSeconds()
        {
            Assert.IsTrue(TimeRangeUtility.TryParseTimestamp("01:02:03", out var result));
            Assert.AreEqual(new TimeSpan(1, 2, 3), result);
        }

        [TestMethod]
        public void TryParseTimestampParsesSingleDigitComponents()
        {
            Assert.IsTrue(TimeRangeUtility.TryParseTimestamp("1:2:3", out var result));
            Assert.AreEqual(new TimeSpan(1, 2, 3), result);
        }

        [TestMethod]
        public void TryParseTimestampParsesFractionalSeconds()
        {
            Assert.IsTrue(TimeRangeUtility.TryParseTimestamp("00:00:01.500", out var result));
            Assert.AreEqual(TimeSpan.FromSeconds(1.5), result);
        }

        [TestMethod]
        public void TryParseTimestampRejectsTooManyComponents()
        {
            Assert.IsFalse(TimeRangeUtility.TryParseTimestamp("1:2:3:4", out var result));
            Assert.IsNull(result);
        }

        [TestMethod]
        public void TryParseTimestampRejectsSingleComponent()
        {
            Assert.IsFalse(TimeRangeUtility.TryParseTimestamp("90", out _));
        }

        [TestMethod]
        public void TryParseTimestampRejectsInvalidMinutesOrSeconds()
        {
            Assert.IsFalse(TimeRangeUtility.TryParseTimestamp("00:60", out _));
            Assert.IsFalse(TimeRangeUtility.TryParseTimestamp("00:00:60", out _));
        }

        [TestMethod]
        public void TryParseTimestampRejectsNonNumericComponents()
        {
            Assert.IsFalse(TimeRangeUtility.TryParseTimestamp("abc", out _));
            Assert.IsFalse(TimeRangeUtility.TryParseTimestamp("00:ab", out _));
            Assert.IsFalse(TimeRangeUtility.TryParseTimestamp("-1:00", out _));
            Assert.IsFalse(TimeRangeUtility.TryParseTimestamp("1.5:00:00", out _));
        }

        [TestMethod]
        public void FormatReturnsEmptyStringForNull()
        {
            Assert.AreEqual(string.Empty, TimeRangeUtility.Format(null));
        }

        [TestMethod]
        public void FormatIncludesHoursMinutesAndSeconds()
        {
            Assert.AreEqual("00:01:30", TimeRangeUtility.Format(TimeSpan.FromSeconds(90)));
            Assert.AreEqual("01:02:03", TimeRangeUtility.Format(new TimeSpan(1, 2, 3)));
        }

        [TestMethod]
        public void FormatIncludesMilliseconds()
        {
            Assert.AreEqual("00:00:01.500", TimeRangeUtility.Format(TimeSpan.FromSeconds(1.5)));
        }

        [TestMethod]
        public void ValidateReturnsNullForNoTimes()
        {
            string error = TimeRangeUtility.Validate(null,
                                                     null,
                                                     TimeSpan.FromMinutes(10),
                                                     out var start,
                                                     out var end);

            Assert.IsNull(error);
            Assert.IsNull(start);
            Assert.IsNull(end);
        }

        [TestMethod]
        public void ValidateReturnsValuesForValidTimes()
        {
            string error = TimeRangeUtility.Validate("00:00:10",
                                                     "00:01:00",
                                                     TimeSpan.FromMinutes(10),
                                                     out var start,
                                                     out var end);

            Assert.IsNull(error);
            Assert.AreEqual(TimeSpan.FromSeconds(10), start);
            Assert.AreEqual(TimeSpan.FromMinutes(1), end);
        }

        [TestMethod]
        public void ValidateReturnsErrorForInvalidFormat()
        {
            string error = TimeRangeUtility.Validate("abc",
                                                     null,
                                                     TimeSpan.FromMinutes(10),
                                                     out _,
                                                     out _);

            StringAssert.Contains(error, "Start time");
        }

        [TestMethod]
        public void ValidateReturnsErrorWhenStartExceedsDuration()
        {
            string error = TimeRangeUtility.Validate("00:10:00",
                                                     null,
                                                     TimeSpan.FromMinutes(10),
                                                     out _,
                                                     out _);

            StringAssert.Contains(error, "source duration");
        }

        [TestMethod]
        public void ValidateReturnsErrorWhenEndExceedsDuration()
        {
            string error = TimeRangeUtility.Validate(null,
                                                     "00:10:01",
                                                     TimeSpan.FromMinutes(10),
                                                     out _,
                                                     out _);

            StringAssert.Contains(error, "source duration");
        }

        [TestMethod]
        public void ValidateReturnsErrorWhenEndIsNotAfterStart()
        {
            string error = TimeRangeUtility.Validate("00:01:00",
                                                     "00:01:00",
                                                     TimeSpan.FromMinutes(10),
                                                     out _,
                                                     out _);

            StringAssert.Contains(error, "End time must be greater than the start time.");
        }

        [TestMethod]
        public void ValidateReturnsErrorWhenEndIsZero()
        {
            string error = TimeRangeUtility.Validate(null,
                                                     "00:00",
                                                     TimeSpan.FromMinutes(10),
                                                     out _,
                                                     out _);

            StringAssert.Contains(error, "End time must be greater than zero.");
        }
    }
}
