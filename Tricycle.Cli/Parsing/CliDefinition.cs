namespace Tricycle.Cli.Parsing
{
    /// <summary>
    /// The command tree of the Tricycle command-line interface.
    /// </summary>
    public static class CliDefinition
    {
        public const string RootName = "tricycle";

        public static CommandDefinition Create()
        {
            var root = new CommandDefinition(RootName, "Transcode video with ffmpeg");

            root.AddOption(OptionDefinition.Flag("--version", "Show version information"));
            root.AddCommand(CreateProbe());
            root.AddCommand(CreatePlan());
            root.AddCommand(CreateConvert());
            root.AddCommand(CreateQueue());

            return root;
        }

        static CommandDefinition CreateProbe()
        {
            return new CommandDefinition("probe", "Inspect a media file with ffprobe")
                .AddArgument(new ArgumentDefinition("file", "Media file to inspect"))
                .AddOption(OptionDefinition.Flag("--json", "Print the media information as JSON"));
        }

        static CommandDefinition CreatePlan()
        {
            var command = new CommandDefinition(
                "plan",
                "Print the ffmpeg arguments for a transcode without running anything");

            command.AddArgument(new ArgumentDefinition("source", "Input media file"));
            AddTranscodeOptions(command);
            command.AddOption(OptionDefinition.Flag("--json", "Print the plan as JSON"));

            return command;
        }

        static CommandDefinition CreateConvert()
        {
            var command = new CommandDefinition("convert", "Run a transcode with ffmpeg");

            command.AddArgument(new ArgumentDefinition("source", "Input media file"));
            AddTranscodeOptions(command);
            command.AddOption(new OptionDefinition("--ffmpeg", "path", "ffmpeg executable (default: ffmpeg)"));

            return command;
        }

        static CommandDefinition CreateQueue()
        {
            var queue = new CommandDefinition("queue", "Manage the persisted job queue");

            queue.AddOption(new OptionDefinition("--file",
                                                  "file",
                                                  "Queue file (default: tricycle-queue.json)",
                                                  global: true));

            var add = new CommandDefinition("add", "Add a transcode job to the queue");

            add.AddArgument(new ArgumentDefinition("source", "Input media file"));
            AddTranscodeOptions(add);
            queue.AddCommand(add);

            var run = new CommandDefinition("run", "Run every queued job in order");

            run.AddOption(new OptionDefinition("--ffmpeg", "path", "ffmpeg executable (default: ffmpeg)"));
            queue.AddCommand(run);

            queue.AddCommand(new CommandDefinition("list", "List the jobs in the queue"));

            return queue;
        }

        static void AddTranscodeOptions(CommandDefinition command)
        {
            command.AddOption(new OptionDefinition("--output", "file", "Output file", required: true));
            command.AddOption(new OptionDefinition("--codec",
                                                   "codec",
                                                   "Video codec (default: h264)",
                                                   allowedValues: new[] { "h264", "h265" }));
            command.AddOption(new OptionDefinition("--quality",
                                                   "crf",
                                                   "Constant quality, 0-51, lower is better (default: 20)"));
            command.AddOption(new OptionDefinition("--bitrate", "kbps", "Maximum video bitrate in kbps"));
            command.AddOption(new OptionDefinition("--start", "time", "Start time (HH:MM:SS)"));
            command.AddOption(new OptionDefinition("--end", "time", "End time (HH:MM:SS)"));
            command.AddOption(new OptionDefinition("--tag",
                                                   "key=value",
                                                   "Output metadata tag (repeatable)",
                                                   repeatable: true));
            command.AddOption(OptionDefinition.Flag("--audio-copy",
                                                    "Copy the audio streams instead of re-encoding them"));
        }
    }
}
