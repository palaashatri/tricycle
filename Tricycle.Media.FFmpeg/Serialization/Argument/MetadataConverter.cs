using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Tricycle.Media.FFmpeg.Serialization.Argument
{
    public class MetadataConverter : ArgumentConverter
    {
        public override string Convert(string argName, object value)
        {
            if (value is IDictionary<string, string> dictionary)
            {
                var builder = new StringBuilder();

                foreach (var pair in GetOrderedPairs(dictionary))
                {
                    if (builder.Length > 0)
                    {
                        builder.Append(" ");
                    }

                    string escapedValue = ArgumentSerializationUtility.EscapeValue($"\"{pair.Value}\"");

                    builder.Append(base.Convert(argName, $"{pair.Key}={escapedValue}"));
                }

                return builder.ToString() ?? string.Empty;
            }

            throw new NotSupportedException($"{nameof(value)} must be of type IDictionary<string, string>.");
        }

        static IEnumerable<KeyValuePair<string, string>> GetOrderedPairs(IDictionary<string, string> dictionary)
        {
            var result = dictionary.ToList();
            int index = result.FindIndex(p => string.Equals(p.Key, "title", StringComparison.OrdinalIgnoreCase));

            if (index > 0)
            {
                var title = result[index];

                result.RemoveAt(index);
                result.Insert(0, title);
            }

            return result;
        }
    }
}
