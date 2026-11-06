namespace CatholicConnect.Core.Tests.Support
{
    /// <summary>
    /// Test collection for every class that replaces Serilog's static logger or its log context.
    /// Classes in one collection run one after the other, so they cannot see each other's events.
    /// </summary>
    [CollectionDefinition(Name, DisableParallelization = true)]
    public sealed class SerilogGlobalState
    {
        /// <summary>The collection name used by the tests.</summary>
        public const string Name = "Serilog global logger";
    }
}
