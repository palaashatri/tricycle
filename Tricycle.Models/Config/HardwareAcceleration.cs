namespace Tricycle.Models.Config
{
    /// <summary>
    /// Hardware acceleration preference for video encoding.
    /// </summary>
    public enum HardwareAcceleration
    {
        /// <summary>Use software encoding only.</summary>
        None,

        /// <summary>
        /// Use the best available encoder. NVENC is preferred, then VideoToolbox,
        /// then Quick Sync, then software.
        /// </summary>
        Auto,

        /// <summary>Use NVIDIA NVENC.</summary>
        Nvenc,

        /// <summary>Use Intel Quick Sync Video.</summary>
        Qsv,

        /// <summary>Use Apple VideoToolbox.</summary>
        VideoToolbox
    }
}
