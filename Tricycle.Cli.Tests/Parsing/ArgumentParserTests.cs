using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Tricycle.Cli.Parsing;

namespace Tricycle.Cli.Tests.Parsing
{
    [TestClass]
    public class ArgumentParserTests
    {
        CommandDefinition _root;

        [TestInitialize]
        public void Setup()
        {
            _root = CliDefinition.Create();
        }

        ParseResult Parse(params string[] args)
        {
            return ArgumentParser.Parse(_root, args);
        }

        [TestMethod]
        public void NoArgumentsShowsRootHelp()
        {
            var result = Parse();

            Assert.AreEqual(ParseResultKind.Help, result.Kind);
            StringAssert.Contains(result.HelpText, "Usage:");
            StringAssert.Contains(result.HelpText, "tricycle <command>");
        }

        [TestMethod]
        public void HelpFlagShowsRootHelp()
        {
            var result = Parse("--help");

            Assert.AreEqual(ParseResultKind.Help, result.Kind);
            StringAssert.Contains(result.HelpText, "probe");
            StringAssert.Contains(result.HelpText, "queue");
        }

        [TestMethod]
        public void ShortHelpFlagAfterCommandShowsCommandHelp()
        {
            var result = Parse("plan", "-h");

            Assert.AreEqual(ParseResultKind.Help, result.Kind);
            StringAssert.Contains(result.HelpText, "tricycle plan");
            StringAssert.Contains(result.HelpText, "--output <file>");
            Assert.IsFalse(result.HelpText.Contains("--version"),
                           "Root-only options should not appear in subcommand help.");
        }

        [TestMethod]
        public void VersionFlagReturnsVersion()
        {
            var result = Parse("--version");

            Assert.AreEqual(ParseResultKind.Version, result.Kind);
        }

        [TestMethod]
        public void VersionFlagIsNotAcceptedBySubcommands()
        {
            var ex = Assert.ThrowsException<ParseException>(() => Parse("probe", "--version"));

            StringAssert.Contains(ex.Message, "unknown option '--version'");
        }

        [TestMethod]
        public void ParsesCommandOptionsAndArguments()
        {
            var result = Parse("plan", "input.mkv", "--output", "out.mp4", "--codec", "h265");

            Assert.AreEqual(ParseResultKind.Command, result.Kind);
            Assert.AreEqual("tricycle plan", result.Command.CommandPath);
            Assert.AreEqual("input.mkv", result.Command.GetArgument(0));
            Assert.AreEqual("out.mp4", result.Command.GetOption("--output"));
            Assert.AreEqual("h265", result.Command.GetOption("--codec"));
        }

        [TestMethod]
        public void OptionsMayPrecedePositionals()
        {
            var result = Parse("plan", "--output", "out.mp4", "input.mkv");

            Assert.AreEqual("input.mkv", result.Command.GetArgument(0));
            Assert.AreEqual("out.mp4", result.Command.GetOption("--output"));
        }

        [TestMethod]
        public void SupportsEqualsSyntax()
        {
            var result = Parse("plan", "input.mkv", "--output=out.mp4", "--quality=18");

            Assert.AreEqual("out.mp4", result.Command.GetOption("--output"));
            Assert.AreEqual("18", result.Command.GetOption("--quality"));
        }

        [TestMethod]
        public void CollectsRepeatedOptions()
        {
            var result = Parse("plan",
                               "input.mkv",
                               "--output", "out.mkv",
                               "--tag", "title=A",
                               "--tag", "artist=B");

            CollectionAssert.AreEqual(new[] { "title=A", "artist=B" },
                                      result.Command.GetOptionValues("--tag").ToArray());
        }

        [TestMethod]
        public void FlagsAreRecordedWithoutValue()
        {
            var result = Parse("plan", "input.mkv", "--output", "out.mkv", "--audio-copy");

            Assert.IsTrue(result.Command.HasOption("--audio-copy"));
            Assert.IsNull(result.Command.GetOption("--audio-copy"));
        }

        [TestMethod]
        public void GlobalOptionIsInheritedBySubcommand()
        {
            var result = Parse("queue", "--file", "jobs.json", "add", "input.mkv", "--output", "out.mkv");

            Assert.AreEqual("tricycle queue add", result.Command.CommandPath);
            Assert.AreEqual("jobs.json", result.Command.GetOption("--file"));
        }

        [TestMethod]
        public void GlobalOptionMayFollowSubcommand()
        {
            var result = Parse("queue", "add", "input.mkv", "--output", "out.mkv", "--file", "jobs.json");

            Assert.AreEqual("jobs.json", result.Command.GetOption("--file"));
        }

        [TestMethod]
        public void UnknownOptionThrows()
        {
            var ex = Assert.ThrowsException<ParseException>(() => Parse("plan", "input.mkv", "--wat"));

            StringAssert.Contains(ex.Message, "unknown option '--wat'");
            Assert.AreEqual("tricycle plan", ex.Command.GetCommandPath());
        }

        [TestMethod]
        public void UnknownCommandThrows()
        {
            var ex = Assert.ThrowsException<ParseException>(() => Parse("banana"));

            StringAssert.Contains(ex.Message, "unknown command 'banana'");
            Assert.AreEqual("tricycle", ex.Command.GetCommandPath());
        }

        [TestMethod]
        public void MissingOptionValueThrows()
        {
            var ex = Assert.ThrowsException<ParseException>(() => Parse("plan", "input.mkv", "--output"));

            StringAssert.Contains(ex.Message, "option '--output' requires a value");
        }

        [TestMethod]
        public void MissingRequiredOptionThrows()
        {
            var ex = Assert.ThrowsException<ParseException>(() => Parse("plan", "input.mkv"));

            StringAssert.Contains(ex.Message, "missing required option '--output'");
        }

        [TestMethod]
        public void MissingRequiredArgumentThrows()
        {
            var ex = Assert.ThrowsException<ParseException>(() => Parse("probe"));

            StringAssert.Contains(ex.Message, "missing required argument '<file>'");
        }

        [TestMethod]
        public void UnexpectedArgumentThrows()
        {
            var ex = Assert.ThrowsException<ParseException>(() => Parse("probe", "a.mkv", "b.mkv"));

            StringAssert.Contains(ex.Message, "unexpected argument 'b.mkv'");
        }

        [TestMethod]
        public void InvalidAllowedValueThrows()
        {
            var ex = Assert.ThrowsException<ParseException>(
                () => Parse("plan", "input.mkv", "--output", "out.mkv", "--codec", "vp9"));

            StringAssert.Contains(ex.Message, "invalid value 'vp9' for option '--codec'");
            StringAssert.Contains(ex.Message, "h264, h265");
        }

        [TestMethod]
        public void DuplicateOptionThrows()
        {
            var ex = Assert.ThrowsException<ParseException>(
                () => Parse("plan", "input.mkv", "--output", "a.mp4", "--output", "b.mp4"));

            StringAssert.Contains(ex.Message, "option '--output' can only be specified once");
        }

        [TestMethod]
        public void DoubleDashTreatsRestAsPositionals()
        {
            var result = Parse("probe", "--", "--weird-file.mkv");

            Assert.AreEqual("--weird-file.mkv", result.Command.GetArgument(0));
        }

        [TestMethod]
        public void QueueWithoutSubcommandThrows()
        {
            var ex = Assert.ThrowsException<ParseException>(() => Parse("queue"));

            StringAssert.Contains(ex.Message, "missing command for 'tricycle queue'");
        }
    }
}
