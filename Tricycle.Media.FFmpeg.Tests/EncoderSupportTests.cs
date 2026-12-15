using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Tricycle.Media.FFmpeg.Encoding;
using Tricycle.Models;
using Tricycle.Models.Config;

namespace Tricycle.Media.FFmpeg.Tests
{
    [TestClass]
    public class EncoderSupportTests
    {
        #region Constants

        const string ENCODERS_OUTPUT = @"Encoders:
 V..... = Video
 A..... = Audio
 S..... = Subtitle
 .F.... = Frame-level multithreading
 ..S... = Slice-level multithreading
 ...X.. = Codec is experimental
 ....B. = Supports draw_horiz_band
 .....D = Supports direct rendering method 1
 ------
 V....D libx264              libx264 H.264 / AVC / MPEG-4 AVC / MPEG-4 part 10 (codec h264)
 V....D libx265              libx265 H.265 / HEVC (codec hevc)
 V....D h264_nvenc           NVIDIA NVENC H.264 encoder (codec h264)
 V....D hevc_nvenc           NVIDIA NVENC hevc encoder (codec hevc)
 V....D h264_qsv             H.264 video encoder (Intel Quick Sync Video) (codec h264)
 V....D hevc_qsv             HEVC (Intel Quick Sync Video acceleration) (codec hevc)
 V....D h264_videotoolbox    VideoToolbox H.264 Encoder (codec h264)
 V....D hevc_videotoolbox    VideoToolbox H.265 Encoder (codec hevc)
 A....D aac                  AAC (Advanced Audio Coding)
 A....D ac3                  ATSC A/52A (AC-3)
 S....D subrip               SubRip subtitle
";

        #endregion

        #region Test Methods

        [TestMethod]
        public void ParseDetectsVideoEncodersOnly()
        {
            var support = EncoderSupport.Parse(ENCODERS_OUTPUT);

            Assert.IsTrue(support.Has(HardwareEncoder.LibX264));
            Assert.IsTrue(support.Has(HardwareEncoder.LibX265));
            Assert.IsTrue(support.Has(HardwareEncoder.H264Nvenc));
            Assert.IsTrue(support.Has(HardwareEncoder.HevcNvenc));
            Assert.IsTrue(support.Has(HardwareEncoder.H264Qsv));
            Assert.IsTrue(support.Has(HardwareEncoder.HevcQsv));
            Assert.IsTrue(support.Has(HardwareEncoder.H264VideoToolbox));
            Assert.IsTrue(support.Has(HardwareEncoder.HevcVideoToolbox));
            Assert.AreEqual(8, support.AvailableEncoders.Count);
        }

        [TestMethod]
        public void ParseIgnoresHeadersAndNonVideoEncoders()
        {
            var support = EncoderSupport.Parse("Encoders:\n A....D aac  AAC\n S....D subrip  SubRip\n");

            Assert.AreEqual(0, support.AvailableEncoders.Count);
        }

        [TestMethod]
        public void ParseHandlesEmptyOutput()
        {
            Assert.AreEqual(0, EncoderSupport.Parse(null).AvailableEncoders.Count);
            Assert.AreEqual(0, EncoderSupport.Parse(string.Empty).AvailableEncoders.Count);
            Assert.AreEqual(0, EncoderSupport.Parse("   ").AvailableEncoders.Count);
        }

        [TestMethod]
        public void ParseKeepsAvailableEncodersInStableOrder()
        {
            var support = EncoderSupport.Parse(" V....D hevc_nvenc  hevc\n V....D libx264  x264\n");

            CollectionAssert.AreEqual(new[] { HardwareEncoder.LibX264, HardwareEncoder.HevcNvenc },
                                      support.AvailableEncoders.ToArray());
        }

        [TestMethod]
        public void SelectSoftwareForNone()
        {
            var support = EncoderSupport.Parse(ENCODERS_OUTPUT);

            Assert.AreEqual(HardwareEncoder.LibX264, support.Select(VideoFormat.Avc, HardwareAcceleration.None));
            Assert.AreEqual(HardwareEncoder.LibX265, support.Select(VideoFormat.Hevc, HardwareAcceleration.None));
        }

        [TestMethod]
        public void SelectReturnsNullForNoneWhenSoftwareIsMissing()
        {
            var support = EncoderSupport.Parse(" V....D hevc_nvenc  hevc\n");

            Assert.IsNull(support.Select(VideoFormat.Avc, HardwareAcceleration.None));
        }

        [TestMethod]
        public void SelectRequestedHardwareEncoders()
        {
            var support = EncoderSupport.Parse(ENCODERS_OUTPUT);

            Assert.AreEqual(HardwareEncoder.H264Nvenc, support.Select(VideoFormat.Avc, HardwareAcceleration.Nvenc));
            Assert.AreEqual(HardwareEncoder.HevcNvenc, support.Select(VideoFormat.Hevc, HardwareAcceleration.Nvenc));
            Assert.AreEqual(HardwareEncoder.H264Qsv, support.Select(VideoFormat.Avc, HardwareAcceleration.Qsv));
            Assert.AreEqual(HardwareEncoder.HevcQsv, support.Select(VideoFormat.Hevc, HardwareAcceleration.Qsv));
            Assert.AreEqual(HardwareEncoder.H264VideoToolbox,
                            support.Select(VideoFormat.Avc, HardwareAcceleration.VideoToolbox));
            Assert.AreEqual(HardwareEncoder.HevcVideoToolbox,
                            support.Select(VideoFormat.Hevc, HardwareAcceleration.VideoToolbox));
        }

        [TestMethod]
        public void SelectReturnsNullWhenRequestedHardwareIsMissing()
        {
            var support = EncoderSupport.Parse(" V....D libx264  libx264 (codec h264)\n");

            Assert.IsNull(support.Select(VideoFormat.Avc, HardwareAcceleration.Nvenc));
            Assert.IsNull(support.Select(VideoFormat.Hevc, HardwareAcceleration.Qsv));
            Assert.IsNull(support.Select(VideoFormat.Avc, HardwareAcceleration.VideoToolbox));
        }

        [TestMethod]
        public void AutoPrefersNvenc()
        {
            var support = EncoderSupport.Parse(ENCODERS_OUTPUT);

            Assert.AreEqual(HardwareEncoder.H264Nvenc, support.Select(VideoFormat.Avc, HardwareAcceleration.Auto));
            Assert.AreEqual(HardwareEncoder.HevcNvenc, support.Select(VideoFormat.Hevc, HardwareAcceleration.Auto));
        }

        [TestMethod]
        public void AutoPrefersVideoToolboxOverQsv()
        {
            var support = EncoderSupport.Parse(
                " V....D h264_qsv  qsv\n V....D h264_videotoolbox  vt\n V....D libx264  x264\n");

            Assert.AreEqual(HardwareEncoder.H264VideoToolbox,
                            support.Select(VideoFormat.Avc, HardwareAcceleration.Auto));
        }

        [TestMethod]
        public void AutoFallsBackToQsv()
        {
            var support = EncoderSupport.Parse(" V....D h264_qsv  qsv\n V....D libx264  x264\n");

            Assert.AreEqual(HardwareEncoder.H264Qsv, support.Select(VideoFormat.Avc, HardwareAcceleration.Auto));
        }

        [TestMethod]
        public void AutoFallsBackToSoftware()
        {
            var support = EncoderSupport.Parse(" V....D libx264  x264\n");

            Assert.AreEqual(HardwareEncoder.LibX264, support.Select(VideoFormat.Avc, HardwareAcceleration.Auto));
        }

        [TestMethod]
        public void AutoReturnsNullWhenNothingIsAvailable()
        {
            Assert.IsNull(new EncoderSupport().Select(VideoFormat.Avc, HardwareAcceleration.Auto));
        }

        [TestMethod]
        public void EncoderMetadataIsMapped()
        {
            Assert.AreEqual("hevc_nvenc", HardwareEncoder.HevcNvenc.GetName());
            Assert.AreEqual(VideoFormat.Hevc, HardwareEncoder.HevcNvenc.GetVideoFormat());
            Assert.AreEqual(VideoFormat.Avc, HardwareEncoder.LibX264.GetVideoFormat());
            Assert.AreEqual(HardwareAcceleration.Nvenc, HardwareEncoder.HevcNvenc.GetAcceleration());
            Assert.AreEqual(HardwareAcceleration.None, HardwareEncoder.LibX265.GetAcceleration());
            Assert.IsTrue(HardwareEncoder.HevcNvenc.IsHardware());
            Assert.IsFalse(HardwareEncoder.LibX265.IsHardware());
            Assert.AreEqual(HardwareEncoder.LibX265, HardwareEncoderExtensions.GetSoftwareEncoder(VideoFormat.Hevc));
            Assert.AreEqual(HardwareEncoder.H264Qsv,
                            HardwareEncoderExtensions.GetHardwareEncoder(VideoFormat.Avc, HardwareAcceleration.Qsv));
        }

        [TestMethod]
        public void NvencPresetsAreMappedFromX264Presets()
        {
            Assert.AreEqual("p1", HardwareEncoderExtensions.GetNvencPreset("ultrafast"));
            Assert.AreEqual("p1", HardwareEncoderExtensions.GetNvencPreset("superfast"));
            Assert.AreEqual("p2", HardwareEncoderExtensions.GetNvencPreset("veryfast"));
            Assert.AreEqual("p3", HardwareEncoderExtensions.GetNvencPreset("faster"));
            Assert.AreEqual("p4", HardwareEncoderExtensions.GetNvencPreset("fast"));
            Assert.AreEqual("p5", HardwareEncoderExtensions.GetNvencPreset("medium"));
            Assert.AreEqual("p6", HardwareEncoderExtensions.GetNvencPreset("slow"));
            Assert.AreEqual("p7", HardwareEncoderExtensions.GetNvencPreset("veryslow"));
            Assert.IsNull(HardwareEncoderExtensions.GetNvencPreset("unknown"));
        }

        [TestMethod]
        public void PresetNamesDependOnTheEncoderFamily()
        {
            Assert.AreEqual("p6", HardwareEncoder.HevcNvenc.GetPresetName("slow"));
            Assert.AreEqual("slow", HardwareEncoder.HevcQsv.GetPresetName("slow"));
            Assert.AreEqual("slow", HardwareEncoder.LibX265.GetPresetName("slow"));
            Assert.IsNull(HardwareEncoder.HevcVideoToolbox.GetPresetName("slow"));
            Assert.IsNull(HardwareEncoder.HevcNvenc.GetPresetName(null));
        }

        #endregion
    }
}
