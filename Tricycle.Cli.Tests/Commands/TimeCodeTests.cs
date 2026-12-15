using Microsoft.VisualStudio.TestTools.UnitTesting;
using Tricycle.Cli.Commands;

namespace Tricycle.Cli.Tests.Commands
{
    [TestClass]
    public class TimeCodeTests
    {
        [TestMethod]
        public void ParsesHoursMinutesSeconds()
        {
            Assert.IsTrue(TimeCode.TryParse("01:02:03", out var result));
            Assert.AreEqual(new System.TimeSpan(1, 2, 3), result);
        }

        [TestMethod]
        public void ParsesMinutesSeconds()
        {
            Assert.IsTrue(TimeCode.TryParse("02:03", out var result));
            Assert.AreEqual(new System.TimeSpan(0, 2, 3), result);
        }

        [TestMethod]
        public void ParsesPlainSeconds()
        {
            Assert.IsTrue(TimeCode.TryParse("45", out var result));
            Assert.AreEqual(System.TimeSpan.FromSeconds(45), result);
        }

        [TestMethod]
        public void ParsesFractionalSeconds()
        {
            Assert.IsTrue(TimeCode.TryParse("00:00:01.5", out var result));
            Assert.AreEqual(System.TimeSpan.FromSeconds(1.5), result);
        }

        [TestMethod]
        public void RejectsMinutesAboveSixty()
        {
            Assert.IsFalse(TimeCode.TryParse("1:75", out _));
        }

        [TestMethod]
        public void RejectsGarbage()
        {
            Assert.IsFalse(TimeCode.TryParse("abc", out _));
            Assert.IsFalse(TimeCode.TryParse("", out _));
            Assert.IsFalse(TimeCode.TryParse(null, out _));
        }

        [TestMethod]
        public void RejectsNegativeValues()
        {
            Assert.IsFalse(TimeCode.TryParse("-5", out _));
        }

        [TestMethod]
        public void RejectsTooManyParts()
        {
            Assert.IsFalse(TimeCode.TryParse("1:2:3:4", out _));
        }

        [TestMethod]
        public void FormatsWithMilliseconds()
        {
            Assert.AreEqual("01:02:03.500", TimeCode.Format(new System.TimeSpan(0, 1, 2, 3, 500)));
        }

        [TestMethod]
        public void FormatKeepsHoursAboveTwentyFour()
        {
            Assert.AreEqual("25:00:00.000", TimeCode.Format(System.TimeSpan.FromHours(25)));
        }
    }
}
