using System;
using System.Windows.Input;
using Tricycle.Models.Templates;
using Tricycle.UI.Localization;
using Tricycle.UI.Models;
using Xamarin.Forms;

namespace Tricycle.UI.ViewModels
{
    /// <summary>
    /// A job waiting in the transcode queue.
    /// The settings are a snapshot taken when the job was added so later changes
    /// to the main page do not affect queued jobs.
    /// </summary>
    public class QueueItemViewModel : ViewModelBase
    {
        QueueStatus _status;

        public QueueItemViewModel(string sourceName, string destinationName, JobTemplate settings)
            : this(sourceName, destinationName, settings, null)
        {
        }

        public QueueItemViewModel(string sourceName, string destinationName, JobTemplate settings, string label)
        {
            SourceName = sourceName;
            DestinationName = destinationName;
            Settings = settings;
            Label = label;
            RemoveCommand = new Command(() => Removed?.Invoke(this), () => CanRemove);
        }

        /// <summary>
        /// Gets the source file of the job.
        /// </summary>
        public string SourceName { get; }

        /// <summary>
        /// Gets an optional label shown instead of the source name (for example a
        /// disc title part such as <c>title01 1/3</c>).
        /// </summary>
        public string Label { get; }

        /// <summary>
        /// Gets the name shown in the queue: <see cref="Label"/> when set, otherwise
        /// <see cref="SourceName"/>.
        /// </summary>
        public string DisplayName => string.IsNullOrWhiteSpace(Label) ? SourceName : Label;

        /// <summary>
        /// Gets the destination file planned for the job.
        /// </summary>
        public string DestinationName { get; }

        /// <summary>
        /// Gets the settings snapshot used to run the job.
        /// </summary>
        public JobTemplate Settings { get; }

        /// <summary>
        /// Gets or sets the status of the job.
        /// </summary>
        public QueueStatus Status
        {
            get => _status;
            set
            {
                if (_status == value)
                {
                    return;
                }

                _status = value;

                RaisePropertyChanged();
                RaisePropertyChanged(nameof(StatusText));
                RaisePropertyChanged(nameof(CanRemove));

                ((Command)RemoveCommand).ChangeCanExecute();
            }
        }

        /// <summary>
        /// Gets the localized name of the status.
        /// </summary>
        public string StatusText => GetStatusName(Status);

        /// <summary>
        /// Gets a value indicating whether the job can be removed from the queue.
        /// </summary>
        public bool CanRemove => Status != QueueStatus.Running;

        /// <summary>
        /// Gets the command that removes the job from the queue.
        /// </summary>
        public ICommand RemoveCommand { get; }

        /// <summary>
        /// Occurs when the job should be removed from the queue.
        /// </summary>
        public event Action<QueueItemViewModel> Removed;

        public static string GetStatusName(QueueStatus status)
        {
            switch (status)
            {
                case QueueStatus.Running:
                    return Strings.Get("QueueStatusRunning");
                case QueueStatus.Completed:
                    return Strings.Get("QueueStatusCompleted");
                case QueueStatus.Failed:
                    return Strings.Get("QueueStatusFailed");
                case QueueStatus.Cancelled:
                    return Strings.Get("QueueStatusCancelled");
                case QueueStatus.Pending:
                default:
                    return Strings.Get("QueueStatusPending");
            }
        }
    }
}
