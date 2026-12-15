using System;
using System.Collections.Generic;
using Tricycle.Models;
using Tricycle.Models.Media;

namespace Tricycle.Cli.Tests
{
    /// <summary>
    /// Shared media fixtures so command tests do not need ffprobe.
    /// </summary>
    public static class TestMedia
    {
        public static MediaInfo Create()
        {
            return new MediaInfo()
            {
                FileName = "input.mkv",
                FormatName = "Matroska / WebM",
                Duration = TimeSpan.FromSeconds(90),
                Streams = new List<StreamInfo>()
                {
                    new VideoStreamInfo()
                    {
                        Index = 0,
                        FormatName = "hevc",
                        Dimensions = new Dimensions(1920, 1080),
                        StorageDimensions = new Dimensions(1920, 1080),
                        BitDepth = 10,
                        DynamicRange = DynamicRange.Standard
                    },
                    new AudioStreamInfo()
                    {
                        Index = 1,
                        FormatName = "aac",
                        Format = AudioFormat.Aac,
                        ChannelCount = 2,
                        Language = "eng"
                    },
                    new SubtitleStreamInfo()
                    {
                        Index = 2,
                        FormatName = "subrip",
                        Format = SubtitleFormat.Subrip,
                        SubtitleType = SubtitleType.Text,
                        Language = "eng"
                    }
                }
            };
        }

        public static MediaInfo CreateAudioOnly()
        {
            return new MediaInfo()
            {
                FileName = "audio.m4a",
                FormatName = "MPEG-4 audio",
                Duration = TimeSpan.FromSeconds(30),
                Streams = new List<StreamInfo>()
                {
                    new AudioStreamInfo()
                    {
                        Index = 0,
                        FormatName = "aac",
                        Format = AudioFormat.Aac,
                        ChannelCount = 2
                    }
                }
            };
        }
    }
}
