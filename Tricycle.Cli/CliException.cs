using System;

namespace Tricycle.Cli
{
    /// <summary>
    /// Thrown for expected command failures; the message is printed without a stack trace.
    /// </summary>
    public sealed class CliException : Exception
    {
        public CliException(string message)
            : base(message)
        {
        }

        public CliException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
