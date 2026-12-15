using System;
using Tricycle.IO;
using Tricycle.Media.FFmpeg;
using Tricycle.Media.FFmpeg.Models.Config;
using Tricycle.Models.Jobs;

namespace Tricycle.Cli.Services
{
    /// <summary>
    /// Reuses the media transcoder's argument mapping without starting a process.
    /// </summary>
    public sealed class FFmpegPlanBuilder : MediaTranscoder
    {
        public FFmpegPlanBuilder(IConfigManager<FFmpegConfig> configManager,
                                 IFFmpegArgumentGenerator argumentGenerator)
            : base("ffmpeg", () => throw new InvalidOperationException("Planning does not start a process."),
                   configManager, argumentGenerator)
        {
        }

        /// <summary>
        /// Generates the ffmpeg arguments for a transcode job.
        /// </summary>
        public string BuildArguments(TranscodeJob job)
        {
            return base.GenerateArguments(job);
        }
    }
}
