using System;
using System.Collections.Generic;
using System.Globalization;

namespace Tricycle.UI.Localization
{
    /// <summary>
    /// A language supported by the UI.
    /// </summary>
    public enum Language
    {
        English,
        French
    }

    /// <summary>
    /// Helpers for identifying, naming and selecting a <see cref="Language"/>.
    /// </summary>
    public static class LanguageInfo
    {
        static readonly Language[] _all = { Language.English, Language.French };

        /// <summary>
        /// Gets every language the UI ships with.
        /// </summary>
        public static IReadOnlyList<Language> All => _all;

        /// <summary>
        /// Gets the ISO 639-1 code for a language.
        /// </summary>
        public static string ToCode(this Language language)
        {
            return language == Language.French ? "fr" : "en";
        }

        /// <summary>
        /// Gets the language's name in that language.
        /// </summary>
        public static string ToNativeName(this Language language)
        {
            return language == Language.French ? "Français" : "English";
        }

        /// <summary>
        /// Tries to parse an ISO 639-1 code or an English/French language name.
        /// </summary>
        public static bool TryParse(string value, out Language language)
        {
            language = Language.English;

            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            switch (value.Trim().ToLowerInvariant())
            {
                case "en":
                case "eng":
                case "english":
                    language = Language.English;
                    return true;
                case "fr":
                case "fre":
                case "fra":
                case "french":
                case "français":
                case "francais":
                    language = Language.French;
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Chooses the UI language: an explicitly configured language wins,
        /// then a French OS UI culture, otherwise English.
        /// </summary>
        public static Language Resolve(string configuredLanguage, CultureInfo uiCulture)
        {
            if (TryParse(configuredLanguage, out var configured))
            {
                return configured;
            }

            return IsFrench(uiCulture) ? Language.French : Language.English;
        }

        /// <summary>
        /// Determines whether a culture (or one of its parents) is French.
        /// </summary>
        public static bool IsFrench(CultureInfo culture)
        {
            if (culture == null)
            {
                return false;
            }

            for (var current = culture;
                 (current != null) && !current.Equals(CultureInfo.InvariantCulture);
                 current = current.Parent)
            {
                if (string.Equals(current.TwoLetterISOLanguageName, "fr", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
