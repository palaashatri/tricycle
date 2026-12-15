using Tricycle.Media.FFmpeg.Serialization.Argument;

namespace Tricycle.Media.FFmpeg.Models.Jobs
{
    /// <summary>
    /// ffmpeg options for an NVIDIA NVENC encoder.
    /// </summary>
    public class NvencCodec : Codec
    {
        [Argument("-preset")]
        [ArgumentOrder(1)]
        public string Preset { get; set; }

        [Argument("-tune")]
        [ArgumentOrder(1)]
        public string Tune { get; set; }

        [Argument("-rc")]
        [ArgumentOrder(1)]
        public string RateControl { get; set; }

        [Argument("-cq")]
        [ArgumentOrder(1)]
        public decimal? ConstantQuality { get; set; }

        [Argument("-b:v")]
        [ArgumentOrder(1)]
        public string Bitrate { get; set; }

        [Argument("-maxrate")]
        [ArgumentOrder(1)]
        public string MaxBitrate { get; set; }

        [Argument("-bufsize")]
        [ArgumentOrder(1)]
        public string BufferSize { get; set; }

        public NvencCodec()
        {

        }

        public NvencCodec(string name)
            : base(name)
        {

        }
    }
}
