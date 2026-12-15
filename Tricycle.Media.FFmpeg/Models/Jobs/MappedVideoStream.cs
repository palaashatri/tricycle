using Tricycle.Media.FFmpeg.Serialization.Argument;
using StreamTypeEnum = Tricycle.Models.Media.StreamType;

namespace Tricycle.Media.FFmpeg.Models.Jobs
{
    /// <summary>
    /// A mapped video stream with the stream-level colour tags ffmpeg writes to the
    /// output. Colour tags are encoder independent, unlike x265-only parameters.
    /// </summary>
    public class MappedVideoStream : MappedStream
    {
        /// <summary>Gets or sets the output colour primaries tag (for example "bt2020").</summary>
        [Argument("-color_primaries")]
        public string ColorPrimaries { get; set; }

        /// <summary>Gets or sets the output transfer characteristics tag (for example "smpte2084").</summary>
        [Argument("-color_trc")]
        public string ColorTransfer { get; set; }

        /// <summary>Gets or sets the output colour matrix tag (for example "bt2020nc").</summary>
        [Argument("-colorspace")]
        public string ColorSpace { get; set; }

        /// <summary>Gets or sets the output colour range tag ("tv" or "pc").</summary>
        [Argument("-color_range")]
        public string ColorRange { get; set; }

        public MappedVideoStream()
            : base(StreamTypeEnum.Video)
        {

        }

        public MappedVideoStream(StreamInput input)
            : base(StreamTypeEnum.Video, input)
        {

        }
    }
}
