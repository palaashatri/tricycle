using System;
using System.Collections.Generic;
using System.Linq;

namespace Tricycle.Cli.Parsing
{
    /// <summary>
    /// A small hand-written parser for <c>--long value</c>, <c>--long=value</c>, flags and
    /// positionals. No external dependency is required.
    /// </summary>
    public static class ArgumentParser
    {
        public static ParseResult Parse(CommandDefinition root, IReadOnlyList<string> args)
        {
            if (root == null)
            {
                throw new ArgumentNullException(nameof(root));
            }

            args = args ?? Array.Empty<string>();

            if (args.Count == 0)
            {
                return ParseResult.ForHelp(root);
            }

            var path = new List<CommandDefinition>() { root };
            var positionals = new List<string>();
            var options = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            bool positionalOnly = false;

            for (int i = 0; i < args.Count; i++)
            {
                string token = args[i];
                CommandDefinition current = path[path.Count - 1];

                if (!positionalOnly && token == "--")
                {
                    positionalOnly = true;
                    continue;
                }

                if (!positionalOnly && (token == "-h" || token == "--help"))
                {
                    return ParseResult.ForHelp(current);
                }

                if (!positionalOnly && token == "--version" && path.Count == 1)
                {
                    return ParseResult.ForVersion();
                }

                if (!positionalOnly && token.StartsWith("--", StringComparison.Ordinal))
                {
                    ParseOption(token, args, ref i, path, options);
                    continue;
                }

                if (!positionalOnly && token.Length > 1 && token[0] == '-')
                {
                    throw new ParseException($"unknown option '{token}'", current);
                }

                CommandDefinition subcommand = positionalOnly ? null : current.FindCommand(token);

                if (subcommand != null)
                {
                    path.Add(subcommand);
                    continue;
                }

                if (current.Commands.Count > 0)
                {
                    throw new ParseException($"unknown command '{token}'", current);
                }

                positionals.Add(token);
            }

            var command = path[path.Count - 1];

            if (command.Commands.Count > 0)
            {
                throw new ParseException($"missing command for '{command.GetCommandPath()}'", command);
            }

            ValidatePositionals(command, positionals);
            ValidateRequiredOptions(command, options);

            var frozenOptions = options.ToDictionary(
                pair => pair.Key,
                pair => (IReadOnlyList<string>)pair.Value.AsReadOnly(),
                StringComparer.Ordinal);

            return ParseResult.ForCommand(new ParsedCommand(command,
                                                            path.Select(c => c.Name).ToList(),
                                                            positionals.AsReadOnly(),
                                                            frozenOptions));
        }

        static void ParseOption(string token,
                                IReadOnlyList<string> args,
                                ref int index,
                                IReadOnlyList<CommandDefinition> path,
                                IDictionary<string, List<string>> options)
        {
            CommandDefinition current = path[path.Count - 1];
            string name = token;
            string inlineValue = null;
            int equalsIndex = token.IndexOf('=');

            if (equalsIndex > 2)
            {
                name = token.Substring(0, equalsIndex);
                inlineValue = token.Substring(equalsIndex + 1);
            }

            OptionDefinition option = current.FindInheritedOption(name);

            if (option == null)
            {
                throw new ParseException($"unknown option '{name}'", current);
            }

            string value = inlineValue;

            if (option.HasValue)
            {
                if (value == null)
                {
                    if (index + 1 >= args.Count)
                    {
                        throw new ParseException($"option '{name}' requires a value", current);
                    }

                    value = args[++index];
                }

                if (option.AllowedValues.Count > 0 &&
                    !option.AllowedValues.Contains(value, StringComparer.Ordinal))
                {
                    throw new ParseException(
                        $"invalid value '{value}' for option '{name}' " +
                        $"(expected one of: {string.Join(", ", option.AllowedValues)})",
                        current);
                }
            }
            else if (inlineValue != null)
            {
                throw new ParseException($"option '{name}' does not take a value", current);
            }

            if (!options.TryGetValue(name, out var values))
            {
                values = new List<string>();
                options[name] = values;
            }
            else if (!option.Repeatable)
            {
                throw new ParseException($"option '{name}' can only be specified once", current);
            }

            values.Add(value);
        }

        static void ValidatePositionals(CommandDefinition command, IReadOnlyList<string> positionals)
        {
            for (int i = 0; i < command.Arguments.Count; i++)
            {
                ArgumentDefinition argument = command.Arguments[i];

                if (argument.Required && i >= positionals.Count)
                {
                    throw new ParseException($"missing required argument '{argument.GetDisplayName()}'", command);
                }
            }

            if (positionals.Count > command.Arguments.Count)
            {
                throw new ParseException($"unexpected argument '{positionals[command.Arguments.Count]}'", command);
            }
        }

        static void ValidateRequiredOptions(CommandDefinition command, IDictionary<string, List<string>> options)
        {
            foreach (OptionDefinition option in command.GetInheritedOptions())
            {
                if (option.Required && !options.ContainsKey(option.Name))
                {
                    throw new ParseException($"missing required option '{option.Name}'", command);
                }
            }
        }
    }
}
