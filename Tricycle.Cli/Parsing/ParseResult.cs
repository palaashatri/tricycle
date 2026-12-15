namespace Tricycle.Cli.Parsing
{
    public enum ParseResultKind
    {
        Command,
        Help,
        Version
    }

    /// <summary>
    /// Describes what the parser found: a command to run, or a request for help or the version.
    /// </summary>
    public sealed class ParseResult
    {
        ParseResult(ParseResultKind kind, ParsedCommand command, string helpText)
        {
            Kind = kind;
            Command = command;
            HelpText = helpText;
        }

        public ParseResultKind Kind { get; }

        /// <summary>
        /// Gets the parsed command when <see cref="Kind"/> is <see cref="ParseResultKind.Command"/>.
        /// </summary>
        public ParsedCommand Command { get; }

        /// <summary>
        /// Gets the help text when <see cref="Kind"/> is <see cref="ParseResultKind.Help"/>.
        /// </summary>
        public string HelpText { get; }

        public static ParseResult ForCommand(ParsedCommand command)
        {
            return new ParseResult(ParseResultKind.Command, command, null);
        }

        public static ParseResult ForHelp(CommandDefinition command)
        {
            return new ParseResult(ParseResultKind.Help, null, HelpTextBuilder.Build(command));
        }

        public static ParseResult ForVersion()
        {
            return new ParseResult(ParseResultKind.Version, null, null);
        }
    }
}
