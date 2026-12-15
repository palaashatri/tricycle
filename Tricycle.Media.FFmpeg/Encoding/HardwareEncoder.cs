namespace Tricycle.Media.FFmpeg.Encoding
{
    /// <summary>
    /// The video encoders Tricycle knows how to drive.
    /// </summary>
    public enum HardwareEncoder
    {
        /// <summary>The libx264 software encoder (H.264).</summary>
        LibX264,

        /// <summary>The libx265 software encoder (HEVC).</summary>
        LibX265,

        /// <summary>The NVIDIA NVENC H.264 encoder.</summary>
        H264Nvenc,

        /// <summary>The NVIDIA NVENC HEVC encoder.</summary>
        HevcNvenc,

        /// <summary>The Intel Quick Sync H.264 encoder.</summary>
        H264Qsv,

        /// <summary>The Intel Quick Sync HEVC encoder.</summary>
        HevcQsv,

        /// <summary>The Apple VideoToolbox H.264 encoder.</summary>
        H264VideoToolbox,

        /// <summary>The Apple VideoToolbox HEVC encoder.</summary>
        HevcVideoToolbox
    }
}
