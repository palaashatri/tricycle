using System;
using System.Collections.Generic;

namespace Tricycle.Cli.Parsing
{
    /// <summary>
    /// The result of parsing command-line arguments.
    /// </summary>
    public sealed class ParsedCommand
    {
        readonly IReadOnlyDictionary<string, IReadOnlyList<string>> _options;

        internal ParsedCommand(CommandDefinition definition,
                               IReadOnlyList<string> path,
                               IReadOnlyList<string> arguments,
                               IReadOnlyDictionary<string, IReadOnlyList<string>> options)
        {
            Definition = definition;
            Path = path;
            Arguments = arguments;
            _options = options;
        }

        public CommandDefinition Definition { get; }

        /// <summary>
        /// Gets the command names from the root to the selected command.
        /// </summary>
        public IReadOnlyList<string> Path { get; }

        /// <summary>
        /// Gets the command path as a single string, for example <c>tricycle queue add</c>.
        /// </summary>
        public string CommandPath => string.Join(" ", Path);

        public IReadOnlyList<string> Arguments { get; }

        public bool HasOption(string name)
        {
            return _options.ContainsKey(name);
        }

        /// <summary>
        /// Gets the last value of an option, or <c>null</c> when it was not specified.
        /// </summary>
        public string GetOption(string name)
        {
            if (_options.TryGetValue(name, out var values) && values.Count > 0)
            {
                return values[values.Count - 1];
            }

            return null;
        }

        /// <summary>
        /// Gets every value of a repeatable option.
        /// </summary>
        public IReadOnlyList<string> GetOptionValues(string name)
        {
            return _options.TryGetValue(name, out var values) ? values : Array.Empty<string>();
        }

        public string GetArgument(int index)
        {
            return index >= 0 && index < Arguments.Count ? Arguments[index] : null;
        }
    }
}
