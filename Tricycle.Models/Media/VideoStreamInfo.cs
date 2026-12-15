namespace Tricycle.Models.Media
{
    public class VideoStreamInfo : StreamInfo
    {
        public Dimensions Dimensions { get; set; }
        public Dimensions StorageDimensions { get; set; }
        public DynamicRange DynamicRange { get; set; }
        public int BitDepth { get; set; }
        public MasterDisplayProperties MasterDisplayProperties { get; set; }
        public LightLevelProperties LightLevelProperties { get; set; }

        /// <summary>
        /// Gets or sets the colour metadata declared by the source stream.
        /// Missing metadata is represented by an empty <see cref="Media.ColorInfo"/>.
        /// </summary>
        public ColorInfo Color { get; set; } = new ColorInfo();

        /// <summary>
        /// Whether the stream carries high dynamic range video. This is true for
        /// both PQ (HDR10) and HLG transfers.
        /// </summary>
        public bool IsHdr => (DynamicRange == global::Tricycle.Models.DynamicRange.High) ||
                             (Color?.HasHdrTransfer() == true);

        /// <summary>
        /// Whether the stream declares a wide colour gamut (for example BT.2020 or
        /// DCI-P3), regardless of its transfer characteristics.
        /// </summary>
        public bool IsWideColorGamut => Color?.IsWideGamut() == true;

        /// <summary>
        /// Whether the stream uses a wide colour gamut but no HDR transfer function.
        /// Such content looks washed out when it is treated as plain BT.709 SDR.
        /// </summary>
        public bool HasWideGamutWithoutHdr => IsWideColorGamut && !IsHdr;

        /// <summary>
        /// Whether the stream should be tone mapped to BT.709 SDR before display or
        /// encoding. Wide gamut content without HDR metadata requires tone mapping.
        /// </summary>
        public bool RequiresToneMapping => HasWideGamutWithoutHdr;

        public VideoStreamInfo()
        {
            StreamType = StreamType.Video;
        }
    }
}
