namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ISacramentImportRepository: answers with the values a test sets and records what it was asked (the kind, the staged rows, the batch).
    /// </summary>
    public sealed class FakeSacramentImportRepository: ISacramentImportRepository
    {
        /// <summary>Gets or sets the summary answered by GetSummaryAsync and StageAsync.</summary>
        public SacramentImportSummaryResult? Summary { get; set; } = new() { BatchId = 5, FileName = "register.xlsx", TotalRows = 2 };

        /// <summary>Gets or sets the page answered by GetRowsAsync.</summary>
        public PagedResult<SacramentImportRowResult> Page { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by ConfirmAsync.</summary>
        public SacramentImportCommitResult Commit { get; set; } = new() { Result = 1, Imported = 2 };

        /// <summary>Gets or sets the result answered by DiscardAsync.</summary>
        public int Discarded { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the register of the last call.</summary>
        public SacramentImportKind? Kind { get; private set; }

        /// <summary>Gets the file name of the last stage.</summary>
        public string? StagedFileName { get; private set; }

        /// <summary>Gets the rows of the last stage.</summary>
        public IReadOnlyList<SacramentImportRowDTO> StagedRows { get; private set; } = [];

        /// <summary>Gets the batch of the last confirm.</summary>
        public int ConfirmedBatchId { get; private set; }

        /// <summary>Records the kind and returns the configured summary.</summary>
        /// <param name="kind">The register.</param>
        /// <returns>The configured summary.</returns>
        public Task<SacramentImportSummaryResult?> GetSummaryAsync(SacramentImportKind kind)
        {
            Record(kind);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Summary);
        }

        /// <summary>Records the kind and returns the configured page.</summary>
        /// <param name="kind">The register.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<SacramentImportRowResult>> GetRowsAsync(SacramentImportKind kind, ImportRowQueryDTO query)
        {
            Record(kind);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the stage and returns the configured summary.</summary>
        /// <param name="kind">The register.</param>
        /// <param name="fileName">The file name.</param>
        /// <param name="rows">The rows.</param>
        /// <returns>The configured summary.</returns>
        public Task<SacramentImportSummaryResult> StageAsync(SacramentImportKind kind, string fileName, IReadOnlyList<SacramentImportRowDTO> rows)
        {
            Record(kind);
            StagedFileName = fileName;
            StagedRows = rows;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Summary ?? new SacramentImportSummaryResult());
        }

        /// <summary>Records the confirm and returns the configured outcome.</summary>
        /// <param name="kind">The register.</param>
        /// <param name="batchId">The batch.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SacramentImportCommitResult> ConfirmAsync(SacramentImportKind kind, int batchId)
        {
            Record(kind);
            ConfirmedBatchId = batchId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Commit);
        }

        /// <summary>Records the kind and returns the configured result.</summary>
        /// <param name="kind">The register.</param>
        /// <returns>The configured result.</returns>
        public Task<int> DiscardAsync(SacramentImportKind kind)
        {
            Record(kind);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Discarded);
        }

        /// <summary>Counts a call and keeps its kind.</summary>
        /// <param name="kind">The register.</param>
        public void Record(SacramentImportKind kind)
        {
            Calls++;
            Kind = kind;
        }
    }
}
