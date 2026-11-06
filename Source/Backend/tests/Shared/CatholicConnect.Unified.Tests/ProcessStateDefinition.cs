namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Collection definition for tests that change process-wide state (environment variables, the current directory).
    /// Tests in this collection never run in parallel with other tests.
    /// </summary>
    [CollectionDefinition(Name, DisableParallelization = true)]
    public sealed class ProcessStateDefinition
    {
        /// <summary>The collection name used by <see cref="CollectionAttribute"/>.</summary>
        public const string Name = "ProcessState";
    }
}
