using Tricycle.Media.FFmpeg.Serialization.Argument;

namespace Tricycle.Media.FFmpeg.Models.Jobs
{
    /// <summary>
    /// ffmpeg options for an Intel Quick Sync Video encoder.
    /// </summary>
    public class QsvCodec : Codec
    {
        [Argument("-preset")]
        [ArgumentOrder(1)]
        public string Preset { get; set; }

        [Argument("-global_quality")]
        [ArgumentOrder(1)]
        public decimal? GlobalQuality { get; set; }

        [Argument("-maxrate")]
        [ArgumentOrder(1)]
        public string MaxBitrate { get; set; }

        [Argument("-bufsize")]
        [ArgumentOrder(1)]
        public string BufferSize { get; set; }

        public QsvCodec()
        {

        }

        public QsvCodec(string name)
            : base(name)
        {

        }
    }
}
