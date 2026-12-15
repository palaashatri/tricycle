namespace Tricycle.Models.Media
{
    /// <summary>
    /// Describes the colour metadata declared by a video stream.
    /// Values use the names reported by ffprobe/ffmpeg (for example "bt2020",
    /// "smpte2084", "arib-std-b67" or "bt2020nc"); a null value means the stream
    /// did not declare that piece of metadata.
    /// </summary>
    public class ColorInfo
    {
        /// <summary>Gets or sets the colour primaries (for example "bt709" or "bt2020").</summary>
        public string Primaries { get; set; }

        /// <summary>Gets or sets the transfer characteristics (for example "bt709", "smpte2084" or "arib-std-b67").</summary>
        public string Transfer { get; set; }

        /// <summary>Gets or sets the colour matrix coefficients (for example "bt709" or "bt2020nc").</summary>
        public string Space { get; set; }

        /// <summary>Gets or sets the colour range ("tv" for limited range, "pc" for full range).</summary>
        public string Range { get; set; }

        /// <summary>
        /// Normalizes a colour name for tolerant comparisons. ffmpeg is inconsistent
        /// about punctuation ("bt2020", "bt.2020", "BT-2020"), so the value is
        /// lower-cased and separators are removed.
        /// </summary>
        /// <param name="value">The colour name to normalize.</param>
        /// <returns>The normalized name, or null when <paramref name="value"/> is null.</returns>
        public static string Normalize(string value)
        {
            if (value == null)
            {
                return null;
            }

            return value.Trim()
                        .ToLowerInvariant()
                        .Replace(".", string.Empty)
                        .Replace("-", string.Empty)
                        .Replace("_", string.Empty)
                        .Replace(" ", string.Empty);
        }

        /// <summary>
        /// Whether the primaries or colour space describe a gamut wider than BT.709.
        /// BT.2020 is the wide gamut used by UHD/HDR content; DCI-P3 and film are
        /// also wider than Rec. 709, so they are accepted as well.
        /// </summary>
        public bool IsWideGamut()
        {
            switch (Normalize(Primaries))
            {
                case "bt2020":
                case "smpte431":
                case "smpte432":
                case "dcip3":
                case "displayp3":
                case "film":
                    return true;
            }

            switch (Normalize(Space))
            {
                case "bt2020nc":
                case "bt2020c":
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Whether the transfer characteristics describe HDR (PQ or HLG).</summary>
        public bool HasHdrTransfer()
        {
            return IsPqTransfer() || IsHlgTransfer();
        }

        /// <summary>Whether the transfer characteristics describe Perceptual Quantizer (HDR10/Dolby Vision).</summary>
        public bool IsPqTransfer()
        {
            switch (Normalize(Transfer))
            {
                case "smpte2084":
                case "pq":
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Whether the transfer characteristics describe Hybrid Log-Gamma.</summary>
        public bool IsHlgTransfer()
        {
            switch (Normalize(Transfer))
            {
                case "aribstdb67":
                case "hlg":
                    return true;
                default:
                    return false;
            }
        }
    }
}
