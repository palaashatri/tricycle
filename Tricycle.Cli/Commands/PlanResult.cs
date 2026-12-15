namespace Tricycle.Cli.Commands
{
    /// <summary>
    /// The JSON document printed by <c>plan --json</c>.
    /// </summary>
    public sealed class PlanResult
    {
        public string Source { get; set; }

        public string Destination { get; set; }

        public string Arguments { get; set; }
    }
}
