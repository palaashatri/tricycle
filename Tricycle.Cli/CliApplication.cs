using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Tricycle.Cli.Commands;
using Tricycle.Cli.Parsing;
using Tricycle.Cli.Queue;
using Tricycle.Cli.Services;
using Tricycle.Diagnostics;
using Tricycle.Diagnostics.Models;
using Tricycle.IO;
using Tricycle.Media;
using Tricycle.Media.FFmpeg;
using Tricycle.Media.FFmpeg.Models.Config;
using Tricycle.Models.Jobs;
using Tricycle.Models.Media;

namespace Tricycle.Cli
{
    /// <summary>
    /// Runs parsed command-line commands. Output is written through the supplied writers so
    /// the application can be tested without a console.
    /// </summary>
    public sealed class CliApplication
    {
        public const string DefaultFFmpegFileName = "ffmpeg";
        public const string DefaultQueueFileName = "tricycle-queue.json";

        readonly TextWriter _output;
        readonly TextWriter _error;
        readonly IMediaInspector _mediaInspector;
        readonly IProcessRunner _processRunner;
        readonly ISerializer<string> _serializer;
        readonly FFmpegPlanBuilder _planBuilder;
        readonly TranscodeJobFactory _jobFactory;
        readonly string _version;

        public CliApplication(TextWriter output,
                              TextWriter error,
                              IMediaInspector mediaInspector,
                              IFFmpegArgumentGenerator argumentGenerator,
                              IConfigManager<FFmpegConfig> ffmpegConfigManager,
                              IProcessRunner processRunner,
                              ISerializer<string> serializer,
                              string version)
        {
            _output = output ?? throw new ArgumentNullException(nameof(output));
            _error = error ?? throw new ArgumentNullException(nameof(error));
            _mediaInspector = mediaInspector ?? throw new ArgumentNullException(nameof(mediaInspector));
            _processRunner = processRunner ?? throw new ArgumentNullException(nameof(processRunner));
            _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
            _version = version ?? "0.0.0";
            _planBuilder = new FFmpegPlanBuilder(
                ffmpegConfigManager ?? throw new ArgumentNullException(nameof(ffmpegConfigManager)),
                argumentGenerator ?? throw new ArgumentNullException(nameof(argumentGenerator)));
            _jobFactory = new TranscodeJobFactory();
        }

        public int Run(IReadOnlyList<string> args)
        {
            ParseResult parse;

            try
            {
                parse = ArgumentParser.Parse(CliDefinition.Create(), args);
            }
            catch (ParseException ex)
            {
                _error.WriteLine($"error: {ex.Message}");
                _error.WriteLine();
                _error.Write(HelpTextBuilder.Build(ex.Command));

                return ExitCodes.UsageError;
            }

            switch (parse.Kind)
            {
                case ParseResultKind.Version:
                    _output.WriteLine($"{CliDefinition.RootName} {_version}");
                    return ExitCodes.Success;
                case ParseResultKind.Help:
                    _output.Write(parse.HelpText);
                    return ExitCodes.Success;
            }

            try
            {
                return Execute(parse.Command);
            }
            catch (CliException ex)
            {
                _error.WriteLine($"error: {ex.Message}");
                return ExitCodes.Failure;
            }
            catch (Exception ex)
            {
                _error.WriteLine($"error: {ex.Message}");
                return ExitCodes.Failure;
            }
        }

        int Execute(ParsedCommand command)
        {
            switch (command.CommandPath)
            {
                case "tricycle probe":
                    return Probe(command);
                case "tricycle plan":
                    return Plan(command);
                case "tricycle convert":
                    return Convert(command);
                case "tricycle queue add":
                    return QueueAdd(command);
                case "tricycle queue list":
                    return QueueList(command);
                case "tricycle queue run":
                    return QueueRun(command);
                default:
                    throw new CliException($"unknown command '{command.CommandPath}'");
            }
        }

        #region probe

        int Probe(ParsedCommand command)
        {
            MediaInfo media = Inspect(command.GetArgument(0));

            if (command.HasOption("--json"))
            {
                _output.WriteLine(_serializer.Serialize(ProbeFormatter.ToResult(media)));
            }
            else
            {
                _output.WriteLine(ProbeFormatter.FormatText(media));
            }

            return ExitCodes.Success;
        }

        MediaInfo Inspect(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                throw new CliException("missing required argument '<file>'");
            }

            MediaInfo result;

            try
            {
                result = _mediaInspector.Inspect(fileName).GetAwaiter().GetResult();
            }
            catch (CliException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new CliException($"could not inspect '{fileName}': {ex.Message}", ex);
            }

            if (result == null)
            {
                throw new CliException($"could not read media information from '{fileName}'");
            }

            return result;
        }

        #endregion

        #region plan / convert

        int Plan(ParsedCommand command)
        {
            TranscodeOptions options = TranscodeOptions.FromCommand(command);
            TranscodeJob job = CreateJob(options);
            string arguments = _planBuilder.BuildArguments(job);

            if (command.HasOption("--json"))
            {
                _output.WriteLine(_serializer.Serialize(new PlanResult()
                {
                    Source = options.Source,
                    Destination = options.Output,
                    Arguments = arguments
                }));
            }
            else
            {
                _output.WriteLine($"{DefaultFFmpegFileName} {arguments}");
            }

            return ExitCodes.Success;
        }

        int Convert(ParsedCommand command)
        {
            TranscodeOptions options = TranscodeOptions.FromCommand(command);
            TranscodeJob job = CreateJob(options);
            string arguments = _planBuilder.BuildArguments(job);
            string ffmpeg = GetValueOrDefault(command.GetOption("--ffmpeg"), DefaultFFmpegFileName);

            return RunFFmpeg(ffmpeg, arguments);
        }

        TranscodeJob CreateJob(TranscodeOptions options)
        {
            MediaInfo media = Inspect(options.Source);

            return _jobFactory.Create(media, options);
        }

        int RunFFmpeg(string ffmpegFileName, string arguments)
        {
            ProcessResult result;

            try
            {
                result = _processRunner.Run(ffmpegFileName, arguments).GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                throw new CliException($"could not run '{ffmpegFileName}': {ex.Message}", ex);
            }

            if (result.ExitCode != 0 && !string.IsNullOrWhiteSpace(result.ErrorData))
            {
                _error.WriteLine(result.ErrorData.TrimEnd());
            }

            return result.ExitCode;
        }

        #endregion

        #region queue

        int QueueAdd(ParsedCommand command)
        {
            TranscodeOptions options = TranscodeOptions.FromCommand(command);
            QueueStore store = CreateQueueStore(command);
            JobQueue queue = store.Load();
            QueuedJob job = queue.Add(options);

            store.Save(queue);

            _output.WriteLine($"Added job {job.Id}");

            return ExitCodes.Success;
        }

        int QueueList(ParsedCommand command)
        {
            JobQueue queue = CreateQueueStore(command).Load();

            foreach (QueuedJob job in queue.Jobs)
            {
                string status = job.Status.ToString().ToLowerInvariant();
                string line = $"#{job.Id,-4} {status,-10} {job.Options?.Source} -> {job.Options?.Output}";

                if (!string.IsNullOrWhiteSpace(job.Error))
                {
                    line += $" ({job.Error})";
                }

                _output.WriteLine(line);
            }

            _output.WriteLine($"{queue.Count} job(s)");

            return ExitCodes.Success;
        }

        int QueueRun(ParsedCommand command)
        {
            QueueStore store = CreateQueueStore(command);
            JobQueue queue = store.Load();
            string ffmpeg = GetValueOrDefault(command.GetOption("--ffmpeg"), DefaultFFmpegFileName);
            int failures = 0;

            QueuedJob job;

            while ((job = queue.Next()) != null)
            {
                if (job.Options == null)
                {
                    failures++;
                    queue.Fail(job.Id, "the job has no options");
                    _error.WriteLine($"Job {job.Id} failed: the job has no options");
                    store.Save(queue);
                    continue;
                }

                _output.WriteLine($"Running job {job.Id}: {job.Options.Source} -> {job.Options.Output}");
                store.Save(queue);

                try
                {
                    TranscodeJob transcodeJob = CreateJob(job.Options);
                    string arguments = _planBuilder.BuildArguments(transcodeJob);
                    int exitCode = RunFFmpeg(ffmpeg, arguments);

                    if (exitCode == 0)
                    {
                        queue.Complete(job.Id);
                        _output.WriteLine($"Job {job.Id} completed");
                    }
                    else
                    {
                        failures++;
                        queue.Fail(job.Id, $"ffmpeg exited with code {exitCode}");
                        _error.WriteLine($"Job {job.Id} failed: ffmpeg exited with code {exitCode}");
                    }
                }
                catch (CliException ex)
                {
                    failures++;
                    queue.Fail(job.Id, ex.Message);
                    _error.WriteLine($"Job {job.Id} failed: {ex.Message}");
                }

                store.Save(queue);
            }

            if (queue.Count == 0)
            {
                _output.WriteLine("The queue is empty.");
            }

            return failures > 0 ? ExitCodes.Failure : ExitCodes.Success;
        }

        QueueStore CreateQueueStore(ParsedCommand command)
        {
            string fileName = GetValueOrDefault(command.GetOption("--file"), DefaultQueueFileName);

            return new QueueStore(_serializer, fileName);
        }

        #endregion

        static string GetValueOrDefault(string value, string defaultValue)
        {
            return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
        }
    }
}
