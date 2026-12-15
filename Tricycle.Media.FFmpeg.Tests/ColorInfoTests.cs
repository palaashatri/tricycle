using Microsoft.VisualStudio.TestTools.UnitTesting;
using Tricycle.Models;
using Tricycle.Models.Media;

namespace Tricycle.Media.FFmpeg.Tests
{
    [TestClass]
    public class ColorInfoTests
    {
        [TestMethod]
        public void NormalizeStripsPunctuationAndCase()
        {
            Assert.AreEqual("bt2020", ColorInfo.Normalize(" BT.2020 "));
            Assert.AreEqual("aribstdb67", ColorInfo.Normalize("ARIB-STD_B67"));
            Assert.AreEqual("smpte2084", ColorInfo.Normalize("SMPTE 2084"));
            Assert.IsNull(ColorInfo.Normalize(null));
        }

        [TestMethod]
        public void IsWideGamutReturnsTrueForWidePrimaries()
        {
            foreach (var primaries in new[] { "bt2020", "smpte431", "smpte432", "film", "BT.2020" })
            {
                var color = new ColorInfo() { Primaries = primaries };

                Assert.IsTrue(color.IsWideGamut(), $"{primaries} should be wide gamut.");
            }
        }

        [TestMethod]
        public void IsWideGamutReturnsTrueForWideColorSpace()
        {
            Assert.IsTrue(new ColorInfo() { Space = "bt2020nc" }.IsWideGamut());
            Assert.IsTrue(new ColorInfo() { Space = "bt2020c" }.IsWideGamut());
        }

        [TestMethod]
        public void IsWideGamutReturnsFalseForBt709OrMissingMetadata()
        {
            Assert.IsFalse(new ColorInfo() { Primaries = "bt709", Space = "bt709" }.IsWideGamut());
            Assert.IsFalse(new ColorInfo().IsWideGamut());
            Assert.IsFalse(new ColorInfo() { Primaries = "bt470bg", Space = "smpte170m" }.IsWideGamut());
        }

        [TestMethod]
        public void HasHdrTransferDetectsPqAndHlg()
        {
            foreach (var transfer in new[] { "smpte2084", "pq", "arib-std-b67", "HLG", "ARIB_STD_B67" })
            {
                var color = new ColorInfo() { Transfer = transfer };

                Assert.IsTrue(color.HasHdrTransfer(), $"{transfer} should be an HDR transfer.");
            }
        }

        [TestMethod]
        public void HasHdrTransferReturnsFalseForSdrTransfers()
        {
            foreach (var transfer in new[] { "bt709", "smpte170m", "gamma22", null })
            {
                Assert.IsFalse(new ColorInfo() { Transfer = transfer }.HasHdrTransfer());
            }
        }

        [TestMethod]
        public void IsPqTransferOnlyMatchesPq()
        {
            Assert.IsTrue(new ColorInfo() { Transfer = "smpte2084" }.IsPqTransfer());
            Assert.IsTrue(new ColorInfo() { Transfer = "pq" }.IsPqTransfer());
            Assert.IsFalse(new ColorInfo() { Transfer = "arib-std-b67" }.IsPqTransfer());
            Assert.IsFalse(new ColorInfo() { Transfer = "bt709" }.IsPqTransfer());
        }

        [TestMethod]
        public void IsHlgTransferOnlyMatchesHlg()
        {
            Assert.IsTrue(new ColorInfo() { Transfer = "arib-std-b67" }.IsHlgTransfer());
            Assert.IsTrue(new ColorInfo() { Transfer = "hlg" }.IsHlgTransfer());
            Assert.IsFalse(new ColorInfo() { Transfer = "smpte2084" }.IsHlgTransfer());
            Assert.IsFalse(new ColorInfo() { Transfer = "bt709" }.IsHlgTransfer());
        }
    }

    [TestClass]
    public class VideoStreamInfoTests
    {
        [TestMethod]
        public void ColorDefaultsToAnEmptyColorInfo()
        {
            var stream = new VideoStreamInfo();

            Assert.IsNotNull(stream.Color);
            Assert.IsNull(stream.Color.Primaries);
            Assert.IsFalse(stream.IsWideColorGamut);
        }

        [TestMethod]
        public void IsHdrReturnsTrueForHighDynamicRange()
        {
            Assert.IsTrue(new VideoStreamInfo() { DynamicRange = DynamicRange.High }.IsHdr);
            Assert.IsFalse(new VideoStreamInfo().IsHdr);
        }

        [TestMethod]
        public void IsHdrReturnsTrueForHdrTransferWithoutDynamicRangeFlag()
        {
            var stream = new VideoStreamInfo()
            {
                DynamicRange = DynamicRange.Standard,
                Color = new ColorInfo() { Transfer = "arib-std-b67" }
            };

            Assert.IsTrue(stream.IsHdr);
        }

        [TestMethod]
        public void IsWideColorGamutUsesColorPrimaries()
        {
            var stream = new VideoStreamInfo()
            {
                Color = new ColorInfo() { Primaries = "bt2020", Transfer = "bt709" }
            };

            Assert.IsTrue(stream.IsWideColorGamut);
            Assert.IsTrue(stream.HasWideGamutWithoutHdr);
            Assert.IsTrue(stream.RequiresToneMapping);
        }

        [TestMethod]
        public void WideGamutWithHdrDoesNotRequireToneMapping()
        {
            var stream = new VideoStreamInfo()
            {
                DynamicRange = DynamicRange.High,
                Color = new ColorInfo() { Primaries = "bt2020", Transfer = "smpte2084" }
            };

            Assert.IsTrue(stream.IsWideColorGamut);
            Assert.IsFalse(stream.HasWideGamutWithoutHdr);
            Assert.IsFalse(stream.RequiresToneMapping);
        }

        [TestMethod]
        public void Bt709SdrIsNotWideGamut()
        {
            var stream = new VideoStreamInfo()
            {
                Color = new ColorInfo() { Primaries = "bt709", Transfer = "bt709", Space = "bt709" }
            };

            Assert.IsFalse(stream.IsWideColorGamut);
            Assert.IsFalse(stream.HasWideGamutWithoutHdr);
            Assert.IsFalse(stream.RequiresToneMapping);
        }
    }
}
