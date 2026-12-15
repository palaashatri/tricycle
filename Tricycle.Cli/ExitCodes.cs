namespace Tricycle.Cli
{
    /// <summary>
    /// Process exit codes used by the command line interface.
    /// </summary>
    public static class ExitCodes
    {
        public const int Success = 0;

        /// <summary>
        /// A command failed, or ffmpeg returned a non-zero exit code.
        /// </summary>
        public const int Failure = 1;

        /// <summary>
        /// The command line was malformed or incomplete.
        /// </summary>
        public const int UsageError = 2;
    }
}
