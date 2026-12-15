namespace Tricycle.Cli.Queue
{
    /// <summary>
    /// The lifecycle state of a queued job.
    /// </summary>
    public enum QueueJobStatus
    {
        Queued,
        Running,
        Completed,
        Failed,
        Cancelled
    }
}
