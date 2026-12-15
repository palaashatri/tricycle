using Tricycle.Cli.Commands;

namespace Tricycle.Cli.Queue
{
    /// <summary>
    /// A transcode job plus its queue state.
    /// </summary>
    public sealed class QueuedJob
    {
        public int Id { get; set; }

        public QueueJobStatus Status { get; set; } = QueueJobStatus.Queued;

        /// <summary>
        /// Gets or sets how many times the job has been started.
        /// </summary>
        public int Attempts { get; set; }

        public TranscodeOptions Options { get; set; }

        /// <summary>
        /// Gets or sets the failure message, if the job failed.
        /// </summary>
        public string Error { get; set; }
    }
}
