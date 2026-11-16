namespace CatholicConnect.Diocese.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IParishImportRepository: answers with the configured checks and outcome, records the rows it received and can throw.
    /// </summary>
    public sealed class FakeParishImportRepository: IParishImportRepository
    {
        /// <summary>Gets or sets the failed checks CheckRowsAsync answers.</summary>
        public List<ParishImportCheckResult> CheckErrors { get; set; } = [];

        /// <summary>Gets or sets the outcome CommitRowsAsync answers.</summary>
        public ParishImportOutcomeResult Outcome { get; set; } = new() { ImportedRows = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the rows the last call received.</summary>
        public IReadOnlyList<ParishImportRowDTO> ReceivedRows { get; private set; } = [];

        /// <summary>Records CheckRowsAsync.</summary>
        /// <param name="rows">The rows.</param>
        /// <returns>The configured failed checks, or throws when Throws is set.</returns>
        public Task<List<ParishImportCheckResult>> CheckRowsAsync(IReadOnlyList<ParishImportRowDTO> rows)
        {
            Calls++;
            ReceivedRows = rows;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(CheckErrors);
        }

        /// <summary>Records CommitRowsAsync.</summary>
        /// <param name="rows">The rows.</param>
        /// <returns>The configured outcome, or throws when Throws is set.</returns>
        public Task<ParishImportOutcomeResult> CommitRowsAsync(IReadOnlyList<ParishImportRowDTO> rows)
        {
            Calls++;
            ReceivedRows = rows;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }
}
