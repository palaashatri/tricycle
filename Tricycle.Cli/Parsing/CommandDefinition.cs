using System;
using System.Collections.Generic;
using System.Linq;

namespace Tricycle.Cli.Parsing
{
    /// <summary>
    /// Describes a command, its options, its positional arguments and its subcommands.
    /// </summary>
    public sealed class CommandDefinition
    {
        readonly List<OptionDefinition> _options = new List<OptionDefinition>();
        readonly List<ArgumentDefinition> _arguments = new List<ArgumentDefinition>();
        readonly List<CommandDefinition> _commands = new List<CommandDefinition>();

        public CommandDefinition(string name, string summary, string description = null)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A command name is required.", nameof(name));
            }

            Name = name;
            Summary = summary;
            Description = description;
        }

        public string Name { get; }

        /// <summary>
        /// Gets the one-line summary shown in the parent command's help.
        /// </summary>
        public string Summary { get; }

        /// <summary>
        /// Gets the long description shown in this command's help.
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// Gets the parent command, or <c>null</c> for the root command.
        /// </summary>
        public CommandDefinition Parent { get; private set; }

        public IReadOnlyList<OptionDefinition> Options => _options;

        public IReadOnlyList<ArgumentDefinition> Arguments => _arguments;

        public IReadOnlyList<CommandDefinition> Commands => _commands;

        public CommandDefinition AddOption(OptionDefinition option)
        {
            if (option == null)
            {
                throw new ArgumentNullException(nameof(option));
            }

            if (FindOption(option.Name) != null)
            {
                throw new ArgumentException($"The option {option.Name} is already defined.", nameof(option));
            }

            _options.Add(option);
            return this;
        }

        public CommandDefinition AddArgument(ArgumentDefinition argument)
        {
            if (argument == null)
            {
                throw new ArgumentNullException(nameof(argument));
            }

            _arguments.Add(argument);
            return this;
        }

        public CommandDefinition AddCommand(CommandDefinition command)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            if (FindCommand(command.Name) != null)
            {
                throw new ArgumentException($"The command {command.Name} is already defined.", nameof(command));
            }

            command.Parent = this;
            _commands.Add(command);
            return this;
        }

        public CommandDefinition FindCommand(string name)
        {
            return _commands.FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.Ordinal));
        }

        public OptionDefinition FindOption(string name)
        {
            return _options.FirstOrDefault(o => string.Equals(o.Name, name, StringComparison.Ordinal));
        }

        /// <summary>
        /// Gets the path from the root command to this command.
        /// </summary>
        public IReadOnlyList<CommandDefinition> GetPath()
        {
            var result = new List<CommandDefinition>();

            for (CommandDefinition current = this; current != null; current = current.Parent)
            {
                result.Insert(0, current);
            }

            return result;
        }

        /// <summary>
        /// Gets the space-separated command path, for example <c>tricycle queue add</c>.
        /// </summary>
        public string GetCommandPath()
        {
            return string.Join(" ", GetPath().Select(c => c.Name));
        }

        /// <summary>
        /// Finds an option on this command, or a global option on one of its ancestors.
        /// </summary>
        public OptionDefinition FindInheritedOption(string name)
        {
            OptionDefinition option = FindOption(name);

            if (option != null)
            {
                return option;
            }

            for (CommandDefinition current = Parent; current != null; current = current.Parent)
            {
                option = current.FindOption(name);

                if (option != null && option.Global)
                {
                    return option;
                }
            }

            return null;
        }

        /// <summary>
        /// Gets the options of this command plus the global options of its ancestors.
        /// </summary>
        public IReadOnlyList<OptionDefinition> GetInheritedOptions()
        {
            var result = new List<OptionDefinition>(Options);

            for (CommandDefinition current = Parent; current != null; current = current.Parent)
            {
                foreach (OptionDefinition option in current.Options)
                {
                    if (option.Global && !result.Any(o => string.Equals(o.Name, option.Name, StringComparison.Ordinal)))
                    {
                        result.Add(option);
                    }
                }
            }

            return result;
        }
    }
}
