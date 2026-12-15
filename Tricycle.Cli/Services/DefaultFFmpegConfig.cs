using System.Collections.Generic;
using Tricycle.Media.FFmpeg.Models.Config;
using Tricycle.Models;
using FFmpegAudioCodec = Tricycle.Media.FFmpeg.Models.Config.AudioCodec;
using FFmpegAudioConfig = Tricycle.Media.FFmpeg.Models.Config.AudioConfig;
using FFmpegVideoCodec = Tricycle.Media.FFmpeg.Models.Config.VideoCodec;
using FFmpegVideoConfig = Tricycle.Media.FFmpeg.Models.Config.VideoConfig;

namespace Tricycle.Cli.Services
{
    /// <summary>
    /// The default ffmpeg configuration, matching the ffmpeg.json shipped with the app.
    /// </summary>
    public static class DefaultFFmpegConfig
    {
        public static FFmpegConfig Create()
        {
            return new FFmpegConfig()
            {
                Video = new FFmpegVideoConfig()
                {
                    Codecs = new Dictionary<VideoFormat, FFmpegVideoCodec>()
                    {
                        { VideoFormat.Avc, new FFmpegVideoCodec("medium") },
                        { VideoFormat.Hevc, new FFmpegVideoCodec("medium") }
                    },
                    CropDetectOptions = "0.125:2:0",
                    DeinterlaceOptions = "bwdif",
                    DenoiseOptions = "hqdn3d=2:1:5:5",
                    TonemapOptions = "hable:desat=0"
                },
                Audio = new FFmpegAudioConfig()
                {
                    Codecs = new Dictionary<AudioFormat, FFmpegAudioCodec>()
                    {
                        { AudioFormat.Aac, new FFmpegAudioCodec("aac") },
                        { AudioFormat.Ac3, new FFmpegAudioCodec("ac3") }
                    }
                },
                Subtitles = new SubtitleConfig()
                {
                    Codecs = new Dictionary<SubtitleFormat, SubtitleCodec>()
                    {
                        { SubtitleFormat.Ssa, new SubtitleCodec("ass") },
                        { SubtitleFormat.TimedText, new SubtitleCodec("mov_text") }
                    }
                }
            };
        }
    }
}
