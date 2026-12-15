using System;
using Tricycle.Models.Config;
using Tricycle.Models.Presets;

namespace Tricycle.Models.Jobs
{
    public class VideoOutputStream : TranscodedOutputStream<VideoFormat>
    {
        public decimal Quality { get; set; }
        public int? MaxBitrate { get; set; }
        public CropParameters CropParameters { get; set; }
        public Dimensions? ScaledDimensions { get; set; }
        public DynamicRange DynamicRange { get; set; }
        public bool CopyHdrMetadata { get; set; }
        public bool Deinterlace { get; set; }
        public bool Denoise { get; set; }
        public bool Tonemap { get; set; }

        /// <summary>
        /// Gets or sets the hardware acceleration preference for this stream.
        /// <see cref="HardwareAcceleration.Auto"/> picks the best available encoder.
        /// </summary>
        public HardwareAcceleration HardwareAcceleration { get; set; }

        /// <summary>
        /// Gets or sets the content preset applied to this stream, if any. The preset
        /// contributes extra encoder options and audio behaviour.
        /// </summary>
        public ContentPreset Preset { get; set; }
    }
}
