using Tricycle.Media.FFmpeg.Serialization.Argument;

namespace Tricycle.Media.FFmpeg.Models.Jobs
{
    /// <summary>
    /// ffmpeg options for an Apple VideoToolbox encoder.
    /// </summary>
    public class VideoToolboxCodec : Codec
    {
        [Argument("-q:v")]
        [ArgumentOrder(1)]
        public decimal? Quality { get; set; }

        [Argument("-b:v")]
        [ArgumentOrder(1)]
        public string Bitrate { get; set; }

        public VideoToolboxCodec()
        {

        }

        public VideoToolboxCodec(string name)
            : base(name)
        {

        }
    }
}
