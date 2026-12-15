namespace Tricycle.UI.Models
{
    /// <summary>
    /// The state of a job in the transcode queue.
    /// </summary>
    public enum QueueStatus
    {
        /// <summary>The job is waiting to be processed.</summary>
        Pending,
        /// <summary>The job is being processed.</summary>
        Running,
        /// <summary>The job finished successfully.</summary>
        Completed,
        /// <summary>The job could not be completed.</summary>
        Failed,
        /// <summary>The job was removed before it could be processed.</summary>
        Cancelled
    }
}
