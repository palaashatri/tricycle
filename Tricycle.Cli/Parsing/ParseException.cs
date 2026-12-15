using System;

namespace Tricycle.Cli.Parsing
{
    /// <summary>
    /// Thrown when command-line arguments are malformed or incomplete.
    /// </summary>
    public sealed class ParseException : Exception
    {
        public ParseException(string message, CommandDefinition command)
            : base(message)
        {
            Command = command;
        }

        /// <summary>
        /// Gets the command whose help should be shown with the error.
        /// </summary>
        public CommandDefinition Command { get; }
    }
}
