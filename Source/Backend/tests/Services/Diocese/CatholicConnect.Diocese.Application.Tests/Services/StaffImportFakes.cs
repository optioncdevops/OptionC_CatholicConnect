namespace CatholicConnect.Diocese.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IStaffImportRepository: returns the configured check errors and commit outcome, records the rows and the default password it was given, and can throw.
    /// </summary>
    public sealed class FakeStaffImportRepository: IStaffImportRepository
    {
        /// <summary>Gets or sets the failed checks CheckRowsAsync returns.</summary>
        public List<StaffImportCheckResult> CheckErrors { get; set; } = [];

        /// <summary>Gets or sets the outcome CommitRowsAsync returns.</summary>
        public StaffImportOutcomeResult Outcome { get; set; } = new() { ImportedRows = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the rows of the last call.</summary>
        public IReadOnlyList<StaffImportRowDTO> ReceivedRows { get; private set; } = [];

        /// <summary>Gets the default password of the last commit.</summary>
        public string? ReceivedPassword { get; private set; }

        /// <summary>Records the rows and answers the configured failed checks.</summary>
        /// <param name="rows">The rows.</param>
        /// <returns>The configured failed checks.</returns>
        public Task<List<StaffImportCheckResult>> CheckRowsAsync(IReadOnlyList<StaffImportRowDTO> rows)
        {
            Calls++;
            ReceivedRows = rows;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(CheckErrors);
        }

        /// <summary>Records the rows and the password and answers the configured outcome.</summary>
        /// <param name="rows">The rows.</param>
        /// <param name="defaultPassword">The default password.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StaffImportOutcomeResult> CommitRowsAsync(IReadOnlyList<StaffImportRowDTO> rows, string defaultPassword)
        {
            Calls++;
            ReceivedRows = rows;
            ReceivedPassword = defaultPassword;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }
}
