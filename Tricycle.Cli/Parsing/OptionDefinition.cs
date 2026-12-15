using System;
using System.Collections.Generic;
using System.Linq;

namespace Tricycle.Cli.Parsing
{
    /// <summary>
    /// Describes a long option such as <c>--output &lt;file&gt;</c>.
    /// </summary>
    public sealed class OptionDefinition
    {
        public OptionDefinition(string name,
                                string valueName = null,
                                string description = null,
                                bool repeatable = false,
                                bool required = false,
                                bool global = false,
                                IEnumerable<string> allowedValues = null)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("An option name is required.", nameof(name));
            }

            Name = name;
            ValueName = valueName;
            Description = description;
            Repeatable = repeatable;
            Required = required;
            Global = global;
            AllowedValues = allowedValues?.ToList() ?? new List<string>();
        }

        /// <summary>
        /// Gets the option name, including the leading dashes (for example <c>--output</c>).
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets the value placeholder, or <c>null</c> for a flag.
        /// </summary>
        public string ValueName { get; }

        public bool HasValue => !string.IsNullOrEmpty(ValueName);

        public string Description { get; }

        /// <summary>
        /// Gets a value indicating whether the option may be specified more than once.
        /// </summary>
        public bool Repeatable { get; }

        /// <summary>
        /// Gets a value indicating whether the option must be specified.
        /// </summary>
        public bool Required { get; }

        /// <summary>
        /// Gets a value indicating whether the option is inherited by subcommands.
        /// </summary>
        public bool Global { get; }

        /// <summary>
        /// Gets the values accepted by the option, or an empty list when any value is accepted.
        /// </summary>
        public IReadOnlyList<string> AllowedValues { get; }

        public static OptionDefinition Flag(string name, string description = null)
        {
            return new OptionDefinition(name, description: description);
        }

        /// <summary>
        /// Gets the option as displayed in help text.
        /// </summary>
        public string GetDisplayName()
        {
            return HasValue ? $"{Name} <{ValueName}>" : Name;
        }
    }
}
