using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Tricycle.Models.Config;
using Tricycle.UI.Localization;

namespace Tricycle.UI.Tests.Localization
{
    [TestClass]
    public class StringsTests
    {
        [TestInitialize]
        public void Setup()
        {
            Strings.SetLanguage(Language.English);
        }

        [TestCleanup]
        public void Cleanup()
        {
            Strings.SetLanguage(Language.English);
        }

        [TestMethod]
        public void KeysAreUnique()
        {
            var keys = Strings.Entries.Select(e => e.Key).ToList();

            Assert.AreEqual(keys.Count, keys.Distinct().Count());
        }

        [TestMethod]
        public void EveryKeyHasANonEmptyEnglishTranslation()
        {
            foreach (var entry in Strings.Entries)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(entry.English), $"{entry.Key} has no English value.");
            }
        }

        [TestMethod]
        public void EveryKeyHasANonEmptyFrenchTranslation()
        {
            foreach (var entry in Strings.Entries)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(entry.French), $"{entry.Key} has no French value.");
            }
        }

        [TestMethod]
        public void GetReturnsTheValueForTheCurrentLanguage()
        {
            Assert.AreEqual("None", Strings.Get("None"));

            Strings.SetLanguage(Language.French);

            Assert.AreEqual("Aucun", Strings.Get("None"));
            Assert.AreEqual(Language.French, Strings.CurrentLanguage);
        }

        [TestMethod]
        public void UnknownKeyFallsBackToEnglish()
        {
            Strings.SetLanguage(Language.French);

            Assert.AreEqual("No Such Key", Strings.Get("No Such Key"));
            Assert.IsFalse(Strings.HasKey("No Such Key"));
        }

        [TestMethod]
        public void MissingFrenchValueFallsBackToEnglish()
        {
            var translation = new Translation("Test", "Hello", null);

            Assert.AreEqual("Hello", translation.Get(Language.French));
            Assert.AreEqual("Hello", translation.Get(Language.English));
        }

        [TestMethod]
        public void ExistsInEnglishFallback()
        {
            const string key = "Cancel";

            Assert.IsTrue(Strings.HasKey(key));
            Assert.AreEqual("Cancel", Strings.Get(Language.English, key));
            Assert.AreEqual("Annuler", Strings.Get(Language.French, key));
        }

        [TestMethod]
        public void FormatSubstitutesArguments()
        {
            Strings.SetLanguage(Language.French);

            StringAssert.StartsWith(Strings.Format("StartTimeInvalid", "hint"), "L'heure de début est invalide.");
        }

        [TestMethod]
        public void TranslateExtensionReturnsTheCurrentLanguage()
        {
            Strings.SetLanguage(Language.French);

            var extension = new TranslateExtension() { Key = "Cancel" };

            Assert.AreEqual("Annuler", extension.ProvideValue(null));
        }

        [TestMethod]
        public void ConfigLanguageWinsOverFrenchCulture()
        {
            var result = LanguageInfo.Resolve("en", new CultureInfo("fr-FR"));

            Assert.AreEqual(Language.English, result);
        }

        [TestMethod]
        public void ConfigLanguageWinsOverEnglishCulture()
        {
            var result = LanguageInfo.Resolve("fr", new CultureInfo("en-US"));

            Assert.AreEqual(Language.French, result);
        }

        [TestMethod]
        public void FrenchCultureIsUsedWhenNoLanguageIsConfigured()
        {
            Assert.AreEqual(Language.French, LanguageInfo.Resolve(null, new CultureInfo("fr-FR")));
            Assert.AreEqual(Language.French, LanguageInfo.Resolve(string.Empty, new CultureInfo("fr-CA")));
            Assert.AreEqual(Language.French, LanguageInfo.Resolve("  ", new CultureInfo("fr")));
        }

        [TestMethod]
        public void EnglishCultureIsUsedWhenNoLanguageIsConfigured()
        {
            Assert.AreEqual(Language.English, LanguageInfo.Resolve(null, new CultureInfo("en-US")));
            Assert.AreEqual(Language.English, LanguageInfo.Resolve(null, new CultureInfo("de-DE")));
        }

        [TestMethod]
        public void EnglishIsUsedWhenNeitherLanguageNorCultureIsKnown()
        {
            Assert.AreEqual(Language.English, LanguageInfo.Resolve(null, null));
            Assert.AreEqual(Language.English, LanguageInfo.Resolve("klingon", CultureInfo.InvariantCulture));
        }

        [TestMethod]
        public void InvalidConfiguredLanguageFallsBackToCulture()
        {
            Assert.AreEqual(Language.French, LanguageInfo.Resolve("de", new CultureInfo("fr-FR")));
            Assert.AreEqual(Language.English, LanguageInfo.Resolve("de", new CultureInfo("en-US")));
        }

        [TestMethod]
        public void TryParseAcceptsCodesAndNames()
        {
            Assert.IsTrue(LanguageInfo.TryParse("fr", out var french));
            Assert.AreEqual(Language.French, french);

            Assert.IsTrue(LanguageInfo.TryParse("French", out french));
            Assert.AreEqual(Language.French, french);

            Assert.IsTrue(LanguageInfo.TryParse("EN", out var english));
            Assert.AreEqual(Language.English, english);

            Assert.IsFalse(LanguageInfo.TryParse("de", out _));
            Assert.IsFalse(LanguageInfo.TryParse(null, out _));
        }

        [TestMethod]
        public void LanguageMetadataIsComplete()
        {
            Assert.AreEqual(2, LanguageInfo.All.Count);
            Assert.AreEqual("en", Language.English.ToCode());
            Assert.AreEqual("fr", Language.French.ToCode());
            Assert.AreEqual("English", Language.English.ToNativeName());
            Assert.AreEqual("Français", Language.French.ToNativeName());
        }

        [TestMethod]
        public void EveryKeyReferencedInXamlExists()
        {
            string root = FindRepositoryRoot();
            var regex = new Regex(@"\{loc:Translate\s+Key=([A-Za-z0-9_]+)\}");
            int count = 0;

            foreach (var file in Directory.GetFiles(Path.Combine(root, "Tricycle.UI"),
                                                    "*.xaml",
                                                    SearchOption.AllDirectories))
            {
                foreach (Match match in regex.Matches(File.ReadAllText(file)))
                {
                    count++;

                    string key = match.Groups[1].Value;

                    Assert.IsTrue(Strings.HasKey(key), $"{file} references the unknown key \"{key}\".");
                }
            }

            Assert.IsTrue(count > 0, "No localized XAML references were found.");
        }

        [TestMethod]
        public void EveryKeyReferencedInCodeExists()
        {
            string root = FindRepositoryRoot();
            var regex = new Regex(@"Strings\.(?:Get|Format)\(\s*""([^""]+)""");
            var projects = new[] { "Tricycle.UI", "Tricycle.UI.Windows", "Tricycle.UI.macOS" };
            int count = 0;

            foreach (var project in projects)
            {
                foreach (var file in Directory.GetFiles(Path.Combine(root, project),
                                                        "*.cs",
                                                        SearchOption.AllDirectories))
                {
                    if (IsBuildOutput(file))
                    {
                        continue;
                    }

                    foreach (Match match in regex.Matches(File.ReadAllText(file)))
                    {
                        count++;

                        string key = match.Groups[1].Value;

                        Assert.IsTrue(Strings.HasKey(key), $"{file} references the unknown key \"{key}\".");
                    }
                }
            }

            Assert.IsTrue(count > 0, "No localized code references were found.");
        }

        [TestMethod]
        public void EveryUserVisibleXamlLiteralIsLocalized()
        {
            string root = FindRepositoryRoot();
            var allowed = new HashSet<string>(StringComparer.Ordinal)
            {
                "kbps",      // unit
                "HH:MM:SS",  // time format
                "AVC",       // codec name
                "HEVC",      // codec name
                "x",         // dimension separator
                ":"          // aspect-ratio separator
            };
            var regex = new Regex(@"(?:Text|Title|Status|Placeholder)=""([^{""][^""]*)""");

            foreach (var file in Directory.GetFiles(Path.Combine(root, "Tricycle.UI"),
                                                    "*.xaml",
                                                    SearchOption.AllDirectories))
            {
                foreach (Match match in regex.Matches(File.ReadAllText(file)))
                {
                    string literal = match.Groups[1].Value;

                    Assert.IsTrue(allowed.Contains(literal),
                                  $"{file} still contains the hard-coded text \"{literal}\".");
                }
            }
        }

        [TestMethod]
        public void TricycleConfigCloneCopiesLanguage()
        {
            var config = new TricycleConfig() { Language = "fr" };
            var clone = config.Clone();

            Assert.AreEqual("fr", clone.Language);
        }

        static bool IsBuildOutput(string path)
        {
            return path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") ||
                   path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}");
        }

        static string FindRepositoryRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null)
            {
                if (Directory.Exists(Path.Combine(directory.FullName, "Tricycle.UI")) &&
                    Directory.Exists(Path.Combine(directory.FullName, "Tricycle.UI.Tests")))
                {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }

            throw new InvalidOperationException("Could not locate the repository root from the test output directory.");
        }
    }
}
