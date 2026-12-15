using System;
using System.IO;
using System.Runtime.Serialization;
using Tricycle.IO;

namespace Tricycle.Cli.Queue
{
    /// <summary>
    /// Loads and saves a <see cref="JobQueue"/> as JSON.
    /// </summary>
    public sealed class QueueStore
    {
        readonly ISerializer<string> _serializer;

        public QueueStore(ISerializer<string> serializer, string fileName)
        {
            _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
            FileName = fileName ?? throw new ArgumentNullException(nameof(fileName));
        }

        public string FileName { get; }

        /// <summary>
        /// Reads the queue, returning an empty queue when the file does not exist.
        /// </summary>
        /// <exception cref="CliException">The file could not be read or parsed.</exception>
        public JobQueue Load()
        {
            if (!File.Exists(FileName))
            {
                return new JobQueue();
            }

            try
            {
                string json = File.ReadAllText(FileName);

                return _serializer.Deserialize<JobQueue>(json) ?? new JobQueue();
            }
            catch (SerializationException ex)
            {
                throw new CliException($"could not parse queue file '{FileName}': {ex.Message}", ex);
            }
            catch (IOException ex)
            {
                throw new CliException($"could not read queue file '{FileName}': {ex.Message}", ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new CliException($"could not read queue file '{FileName}': {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Writes the queue, creating the parent directory if necessary.
        /// </summary>
        /// <exception cref="CliException">The file could not be written.</exception>
        public void Save(JobQueue queue)
        {
            if (queue == null)
            {
                throw new ArgumentNullException(nameof(queue));
            }

            try
            {
                string directory = Path.GetDirectoryName(Path.GetFullPath(FileName));

                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(FileName, _serializer.Serialize(queue));
            }
            catch (SerializationException ex)
            {
                throw new CliException($"could not save queue file '{FileName}': {ex.Message}", ex);
            }
            catch (IOException ex)
            {
                throw new CliException($"could not save queue file '{FileName}': {ex.Message}", ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new CliException($"could not save queue file '{FileName}': {ex.Message}", ex);
            }
        }
    }
}
