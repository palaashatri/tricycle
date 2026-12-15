using Tricycle.Media.FFmpeg.Models.Jobs;

namespace Tricycle.Media.FFmpeg.Encoding
{
    /// <summary>
    /// Creates the ffmpeg codec options that match a selected encoder.
    /// </summary>
    public static class VideoCodecFactory
    {
        /// <summary>
        /// Creates codec options for <paramref name="encoder"/>.
        /// </summary>
        /// <param name="encoder">The encoder that will be used.</param>
        /// <param name="quality">The quality value (CRF, CQ, global quality or q value).</param>
        /// <param name="preset">The configured x264/x265 preset name, if any.</param>
        /// <param name="maxBitrate">The maximum bitrate in kbps, if any.</param>
        /// <returns>The codec options to attach to a mapped video stream.</returns>
        public static Codec Create(HardwareEncoder encoder, decimal quality, string preset, int? maxBitrate)
        {
            string name = encoder.GetName();
            string presetName = encoder.GetPresetName(preset);
            string maxBitrateValue = (maxBitrate.HasValue && maxBitrate.Value > 0) ? $"{maxBitrate.Value}k" : null;
            string bufferSizeValue = maxBitrateValue != null ? $"{(long)maxBitrate.Value * 2}k" : null;

            switch (encoder)
            {
                case HardwareEncoder.LibX264:
                case HardwareEncoder.LibX265:
                    X26xCodec x26x = encoder == HardwareEncoder.LibX265
                                     ? new X265Codec(name)
                                     : new X26xCodec(name);

                    x26x.Preset = presetName;
                    x26x.Crf = quality;
                    x26x.MaxBitrate = maxBitrateValue;
                    x26x.BufferSize = bufferSizeValue;

                    return x26x;
                case HardwareEncoder.H264Nvenc:
                case HardwareEncoder.HevcNvenc:
                    return new NvencCodec(name)
                    {
                        Preset = presetName,
                        RateControl = "vbr",
                        ConstantQuality = quality,
                        Bitrate = maxBitrateValue == null ? "0" : null,
                        MaxBitrate = maxBitrateValue,
                        BufferSize = bufferSizeValue
                    };
                case HardwareEncoder.H264Qsv:
                case HardwareEncoder.HevcQsv:
                    return new QsvCodec(name)
                    {
                        Preset = presetName,
                        GlobalQuality = quality,
                        MaxBitrate = maxBitrateValue,
                        BufferSize = bufferSizeValue
                    };
                case HardwareEncoder.H264VideoToolbox:
                case HardwareEncoder.HevcVideoToolbox:
                    return new VideoToolboxCodec(name)
                    {
                        Quality = quality,
                        Bitrate = maxBitrateValue
                    };
                default:
                    return new Codec(name);
            }
        }
    }
}
