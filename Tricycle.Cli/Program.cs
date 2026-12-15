using System;
using System.Reflection;
using Tricycle.Cli.Services;
using Tricycle.Diagnostics;
using Tricycle.Diagnostics.Utilities;
using Tricycle.IO;
using Tricycle.Media.FFmpeg;
using Tricycle.Media.FFmpeg.Models.Config;
using Tricycle.Media.FFmpeg.Serialization.Argument;

namespace Tricycle.Cli
{
    public static class Program
    {
        public static int Main(string[] args)
        {
            var processCreator = new Func<IProcess>(() => new ProcessWrapper());
            var processRunner = new ProcessRunner(processCreator);
            var serializer = new JsonSerializer();
            var mediaInspector = new MediaInspector(GetFFprobeFileName(),
                                                    processRunner,
                                                    ProcessUtility.Self,
                                                    serializer);
            var argumentGenerator = new FFmpegArgumentGenerator(new ArgumentPropertyReflector());
            var configManager = new InMemoryConfigManager<FFmpegConfig>(DefaultFFmpegConfig.Create());

            var application = new CliApplication(Console.Out,
                                                 Console.Error,
                                                 mediaInspector,
                                                 argumentGenerator,
                                                 configManager,
                                                 processRunner,
                                                 serializer,
                                                 GetVersion());

            return application.Run(args);
        }

        static string GetFFprobeFileName()
        {
            string value = Environment.GetEnvironmentVariable("TRICYCLE_FFPROBE");

            return string.IsNullOrWhiteSpace(value) ? "ffprobe" : value;
        }

        static string GetVersion()
        {
            Version version = Assembly.GetExecutingAssembly().GetName().Version;

            return version == null ? "0.0.0" : version.ToString(3);
        }
    }
}
