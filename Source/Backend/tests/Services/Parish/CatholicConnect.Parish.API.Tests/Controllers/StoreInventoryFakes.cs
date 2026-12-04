namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IStoreInventoryService: every method answers with the same configured ResultArgs and records its name and its argument.
    /// </summary>
    public sealed class FakeStoreInventoryService: IStoreInventoryService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received, or null for the read that takes none.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetStockBalanceAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStockBalanceAsync(StoreStockBalanceQueryDTO query)
        {
            return Record(nameof(GetStockBalanceAsync), query);
        }

        /// <summary>Records GetStockSummaryAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStockSummaryAsync()
        {
            return Record(nameof(GetStockSummaryAsync), null);
        }

        /// <summary>Records GetStockMovementsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStockMovementsAsync(StoreStockMovementQueryDTO query)
        {
            return Record(nameof(GetStockMovementsAsync), query);
        }

        /// <summary>Records GetMovementReportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMovementReportAsync(StoreMovementReportQueryDTO query)
        {
            return Record(nameof(GetMovementReportAsync), query);
        }

        /// <summary>Records GetLowStockAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetLowStockAsync(StoreLowStockQueryDTO query)
        {
            return Record(nameof(GetLowStockAsync), query);
        }

        /// <summary>Records GetStockItemOptionsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStockItemOptionsAsync(StoreStockItemOptionsQueryDTO query)
        {
            return Record(nameof(GetStockItemOptionsAsync), query);
        }

        /// <summary>Records PrintStockBalanceAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PrintStockBalanceAsync(StoreStockBalanceQueryDTO query)
        {
            return Record(nameof(PrintStockBalanceAsync), query);
        }

        /// <summary>Records ExportStockBalanceAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportStockBalanceAsync(StoreStockBalanceQueryDTO query)
        {
            return Record(nameof(ExportStockBalanceAsync), query);
        }

        /// <summary>Records PrintStockMovementsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PrintStockMovementsAsync(StoreStockMovementQueryDTO query)
        {
            return Record(nameof(PrintStockMovementsAsync), query);
        }

        /// <summary>Records ExportStockMovementsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportStockMovementsAsync(StoreStockMovementQueryDTO query)
        {
            return Record(nameof(ExportStockMovementsAsync), query);
        }

        /// <summary>Records PrintLowStockAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PrintLowStockAsync(StoreLowStockQueryDTO query)
        {
            return Record(nameof(PrintLowStockAsync), query);
        }

        /// <summary>Records ExportLowStockAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportLowStockAsync(StoreLowStockQueryDTO query)
        {
            return Record(nameof(ExportLowStockAsync), query);
        }

        /// <summary>Records SaveStockInAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveStockInAsync(StoreStockInDTO input)
        {
            return Record(nameof(SaveStockInAsync), input);
        }

        /// <summary>Records SaveStockOutAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveStockOutAsync(StoreStockOutDTO input)
        {
            return Record(nameof(SaveStockOutAsync), input);
        }

        /// <summary>Records SaveAdjustmentAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveAdjustmentAsync(StoreAdjustmentDTO input)
        {
            return Record(nameof(SaveAdjustmentAsync), input);
        }

        /// <summary>Records SaveBulkStockInAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveBulkStockInAsync(StoreBulkStockInDTO input)
        {
            return Record(nameof(SaveBulkStockInAsync), input);
        }

        /// <summary>Records SaveBulkAdjustmentAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveBulkAdjustmentAsync(StoreBulkAdjustmentDTO input)
        {
            return Record(nameof(SaveBulkAdjustmentAsync), input);
        }

        /// <summary>Records ReverseMovementAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ReverseMovementAsync(StoreReversalDTO input)
        {
            return Record(nameof(ReverseMovementAsync), input);
        }
    }
}
