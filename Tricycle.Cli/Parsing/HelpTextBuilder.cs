using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Tricycle.Cli.Parsing
{
    /// <summary>
    /// Renders a <see cref="CommandDefinition"/> as help text.
    /// </summary>
    public static class HelpTextBuilder
    {
        public static string Build(CommandDefinition command)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            var builder = new StringBuilder();
            string title = command.Description ?? command.Summary;

            if (!string.IsNullOrWhiteSpace(title))
            {
                builder.AppendLine($"{command.GetCommandPath()} - {title}");
                builder.AppendLine();
            }

            builder.AppendLine("Usage:");
            builder.AppendLine($"  {BuildUsage(command)}");

            if (command.Commands.Count > 0)
            {
                builder.AppendLine();
                builder.AppendLine("Commands:");
                AppendTable(builder, command.Commands.Select(c => (GetCommandDisplay(c), c.Summary)));
            }

            if (command.Arguments.Count > 0)
            {
                builder.AppendLine();
                builder.AppendLine("Arguments:");
                AppendTable(builder, command.Arguments.Select(a => (a.GetDisplayName(), a.Description)));
            }

            var options = command.GetInheritedOptions()
                                 .Select(o => (GetOptionDisplay(o), o.Description))
                                 .ToList();

            options.Add(("-h, --help", "Show help for this command"));

            builder.AppendLine();
            builder.AppendLine("Options:");
            AppendTable(builder, options);

            if (command.Commands.Count > 0)
            {
                builder.AppendLine();
                builder.AppendLine($"Run '{command.GetCommandPath()} <command> --help' for details about a command.");
            }

            return builder.ToString().TrimEnd() + Environment.NewLine;
        }

        static string BuildUsage(CommandDefinition command)
        {
            var builder = new StringBuilder(command.GetCommandPath());

            if (command.Commands.Count > 0)
            {
                builder.Append(" <command>");
            }
            else
            {
                foreach (var argument in command.Arguments)
                {
                    builder.Append($" {argument.GetDisplayName()}");
                }

                foreach (var option in command.Options.Where(o => o.Required))
                {
                    builder.Append($" {option.GetDisplayName()}");
                }
            }

            if (command.Options.Any(o => !o.Required) || command.Commands.Count > 0)
            {
                builder.Append(" [options]");
            }

            return builder.ToString();
        }

        static string GetCommandDisplay(CommandDefinition command)
        {
            var arguments = command.Arguments.Select(a => a.GetDisplayName());

            return string.Join(" ", new[] { command.Name }.Concat(arguments));
        }

        static string GetOptionDisplay(OptionDefinition option)
        {
            return $"    {option.GetDisplayName()}";
        }

        static void AppendTable(StringBuilder builder, IEnumerable<(string Left, string Right)> rows)
        {
            var entries = rows.ToList();
            int width = entries.Count == 0 ? 0 : entries.Max(e => e.Left?.Length ?? 0);

            foreach (var (left, right) in entries)
            {
                string line = $"  {(left ?? string.Empty).PadRight(width)}";

                if (!string.IsNullOrWhiteSpace(right))
                {
                    line = line.TrimEnd() + $"  {right}";
                }

                builder.AppendLine(line.TrimEnd());
            }
        }
    }
}
