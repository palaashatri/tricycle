using System;
using System.Collections.Generic;
using System.Linq;
using Tricycle.Cli.Commands;

namespace Tricycle.Cli.Queue
{
    /// <summary>
    /// A first-in-first-out queue of transcode jobs with explicit state transitions.
    /// </summary>
    public sealed class JobQueue
    {
        IList<QueuedJob> _jobs = new List<QueuedJob>();

        public IList<QueuedJob> Jobs
        {
            get => _jobs;
            set => _jobs = value ?? new List<QueuedJob>();
        }

        public int Count => Jobs.Count;

        public int RemainingCount => Jobs.Count(j => j.Status == QueueJobStatus.Queued);

        /// <summary>
        /// Appends a job and assigns it the next id.
        /// </summary>
        public QueuedJob Add(TranscodeOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            var job = new QueuedJob()
            {
                Id = GetNextId(),
                Options = options,
                Status = QueueJobStatus.Queued
            };

            Jobs.Add(job);

            return job;
        }

        public int GetNextId()
        {
            return Jobs.Count > 0 ? Jobs.Max(j => j.Id) + 1 : 1;
        }

        /// <summary>
        /// Takes the next queued job, marks it running and counts the attempt.
        /// </summary>
        /// <returns>The job, or <c>null</c> when nothing is queued.</returns>
        public QueuedJob Next()
        {
            QueuedJob job = Jobs.FirstOrDefault(j => j.Status == QueueJobStatus.Queued);

            if (job != null)
            {
                job.Status = QueueJobStatus.Running;
                job.Attempts++;
            }

            return job;
        }

        public bool Complete(int id)
        {
            return Transition(id, job =>
            {
                job.Status = QueueJobStatus.Completed;
                job.Error = null;
            });
        }

        public bool Fail(int id, string error)
        {
            return Transition(id, job =>
            {
                job.Status = QueueJobStatus.Failed;
                job.Error = error;
            });
        }

        public bool Cancel(int id)
        {
            return Transition(id, job => job.Status = QueueJobStatus.Cancelled);
        }

        public QueuedJob Get(int id)
        {
            return Jobs.FirstOrDefault(j => j.Id == id);
        }

        bool Transition(int id, Action<QueuedJob> transition)
        {
            QueuedJob job = Get(id);

            if (job == null)
            {
                return false;
            }

            transition(job);

            return true;
        }
    }
}
