using System;

namespace Tricycle.Cli.Parsing
{
    /// <summary>
    /// Describes a positional argument such as <c>&lt;source&gt;</c>.
    /// </summary>
    public sealed class ArgumentDefinition
    {
        public ArgumentDefinition(string name, string description = null, bool required = true)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("An argument name is required.", nameof(name));
            }

            Name = name;
            Description = description;
            Required = required;
        }

        public string Name { get; }

        public string Description { get; }

        public bool Required { get; }

        public string GetDisplayName()
        {
            return $"<{Name}>";
        }
    }
}
