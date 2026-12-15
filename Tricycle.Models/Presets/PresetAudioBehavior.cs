namespace Tricycle.Models.Presets
{
    /// <summary>
    /// What a preset does with the audio tracks of a source.
    /// </summary>
    public enum PresetAudioBehavior
    {
        /// <summary>Transcode the audio tracks using the configured codecs.</summary>
        Transcode,

        /// <summary>Copy the audio tracks without re-encoding them.</summary>
        Copy
    }
}
