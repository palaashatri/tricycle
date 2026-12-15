using Microsoft.VisualStudio.TestTools.UnitTesting;
using Tricycle.Media.FFmpeg.Encoding;
using Tricycle.Media.FFmpeg.Models.Jobs;

namespace Tricycle.Media.FFmpeg.Tests
{
    [TestClass]
    public class VideoCodecFactoryTests
    {
        [TestMethod]
        public void CreatesX264Codec()
        {
            var codec = VideoCodecFactory.Create(HardwareEncoder.LibX264, 20, "slow", null) as X26xCodec;

            Assert.IsNotNull(codec);
            Assert.AreEqual("libx264", codec.Name);
            Assert.AreEqual("slow", codec.Preset);
            Assert.AreEqual(20, codec.Crf);
            Assert.IsNull(codec.MaxBitrate);
            Assert.IsNull(codec.BufferSize);
        }

        [TestMethod]
        public void CreatesX265Codec()
        {
            var codec = VideoCodecFactory.Create(HardwareEncoder.LibX265, 18, "medium", 5000);

            Assert.IsInstanceOfType(codec, typeof(X265Codec));
            Assert.AreEqual("libx265", codec.Name);
            Assert.AreEqual("5000k", ((X26xCodec)codec).MaxBitrate);
            Assert.AreEqual("10000k", ((X26xCodec)codec).BufferSize);
        }

        [TestMethod]
        public void CreatesNvencCodecForConstantQuality()
        {
            var codec = VideoCodecFactory.Create(HardwareEncoder.HevcNvenc, 22, "slow", null) as NvencCodec;

            Assert.IsNotNull(codec);
            Assert.AreEqual("hevc_nvenc", codec.Name);
            Assert.AreEqual("p6", codec.Preset);
            Assert.AreEqual("vbr", codec.RateControl);
            Assert.AreEqual(22, codec.ConstantQuality);
            Assert.AreEqual("0", codec.Bitrate);
            Assert.IsNull(codec.MaxBitrate);
            Assert.IsNull(codec.BufferSize);
        }

        [TestMethod]
        public void CreatesNvencCodecForBitrateLimitedQuality()
        {
            var codec = VideoCodecFactory.Create(HardwareEncoder.H264Nvenc, 20, "fast", 8000) as NvencCodec;

            Assert.IsNotNull(codec);
            Assert.AreEqual("h264_nvenc", codec.Name);
            Assert.AreEqual("p4", codec.Preset);
            Assert.AreEqual(20, codec.ConstantQuality);
            Assert.IsNull(codec.Bitrate);
            Assert.AreEqual("8000k", codec.MaxBitrate);
            Assert.AreEqual("16000k", codec.BufferSize);
        }

        [TestMethod]
        public void CreatesQsvCodec()
        {
            var codec = VideoCodecFactory.Create(HardwareEncoder.HevcQsv, 21, "faster", 4000) as QsvCodec;

            Assert.IsNotNull(codec);
            Assert.AreEqual("hevc_qsv", codec.Name);
            Assert.AreEqual("faster", codec.Preset);
            Assert.AreEqual(21, codec.GlobalQuality);
            Assert.AreEqual("4000k", codec.MaxBitrate);
            Assert.AreEqual("8000k", codec.BufferSize);
        }

        [TestMethod]
        public void CreatesVideoToolboxCodec()
        {
            var codec = VideoCodecFactory.Create(HardwareEncoder.H264VideoToolbox, 19, "slow", 6000) as VideoToolboxCodec;

            Assert.IsNotNull(codec);
            Assert.AreEqual("h264_videotoolbox", codec.Name);
            Assert.AreEqual(19, codec.Quality);
            Assert.AreEqual("6000k", codec.Bitrate);
        }
    }
}
