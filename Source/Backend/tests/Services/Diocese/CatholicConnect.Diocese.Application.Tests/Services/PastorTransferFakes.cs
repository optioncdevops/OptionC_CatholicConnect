namespace CatholicConnect.Diocese.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IPastorTransferRepository: answers with the configured values, records the last moves and can throw.
    /// </summary>
    public sealed class FakePastorTransferRepository: IPastorTransferRepository
    {
        /// <summary>Gets or sets the rows of the page answered by GetPastorListAsync.</summary>
        public List<PastorTransferSummaryResult> Rows { get; set; } = [];

        /// <summary>Gets or sets the parishes answered by GetParishListAsync.</summary>
        public List<PastorTransferParishResult> Parishes { get; set; } = [];

        /// <summary>Gets or sets the clusters answered by GetClusterListAsync.</summary>
        public List<PastorTransferClusterResult> Clusters { get; set; } = [];

        /// <summary>Gets or sets the outcome answered by TransferAsync.</summary>
        public PastorTransferOutcomeResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the moves received by the last TransferAsync call.</summary>
        public IReadOnlyList<PastorTransferMoveDTO>? LastMoves { get; private set; }

        /// <summary>Returns a page of the configured rows with the query's paging.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<PastorTransferSummaryResult>> GetPastorListAsync(PastorTransferQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<PastorTransferSummaryResult> { Items = Rows, TotalCount = Rows.Count, PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Returns the configured parishes.</summary>
        /// <returns>The configured parishes.</returns>
        public Task<List<PastorTransferParishResult>> GetParishListAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Parishes);
        }

        /// <summary>Returns the configured clusters.</summary>
        /// <returns>The configured clusters.</returns>
        public Task<List<PastorTransferClusterResult>> GetClusterListAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Clusters);
        }

        /// <summary>Records the moves and returns the configured outcome.</summary>
        /// <param name="moves">The moves.</param>
        /// <returns>The configured outcome.</returns>
        public Task<PastorTransferOutcomeResult> TransferAsync(IReadOnlyList<PastorTransferMoveDTO> moves)
        {
            Calls++;
            LastMoves = moves;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }
}
