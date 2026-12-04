namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IStoreInventoryRepository: every read answers a configured result and every posting a configured outcome; it records the calls and the arguments and
    /// can throw on every call.
    /// </summary>
    public sealed class FakeStoreInventoryRepository: IStoreInventoryRepository
    {
        /// <summary>Gets or sets the page answered by GetBalanceAsync and GetLowStockAsync.</summary>
        public PagedResult<StoreStockBalanceResult> BalancePage { get; set; } = new()
        {
            Items = [new StoreStockBalanceResult { Id = 5, Code = "R1", Name = "Wooden Rosary", CategoryName = "Devotional Items", UnitName = "Piece", Quantity = 4, LowStockLevel = 5, AvailabilityId = 2, LastUpdated = new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc) }],
            TotalCount = 1,
            PageNumber = 1,
            PageSize = 10
        };

        /// <summary>Gets or sets the page answered by GetMovementsAsync.</summary>
        public PagedResult<StoreStockMovementResult> MovementPage { get; set; } = new()
        {
            Items = [new StoreStockMovementResult { Id = 11, ItemId = 5, ItemName = "Wooden Rosary", CategoryName = "Devotional Items", MovementType = 2, QuantityChange = 10, QuantityBefore = 0, QuantityAfter = 10, MovementDate = new DateTime(2026, 11, 20), CreatedAt = new DateTime(2026, 11, 20, 8, 0, 0, DateTimeKind.Utc) }],
            TotalCount = 1,
            PageNumber = 1,
            PageSize = 10
        };

        /// <summary>Gets or sets the report answered by GetMovementReportAsync.</summary>
        public StoreMovementReportResult Report { get; set; } = new()
        {
            Page = new PagedResult<StoreMovementReportRowResult> { Items = [new StoreMovementReportRowResult { Id = 5, Name = "Wooden Rosary", CategoryName = "Devotional Items", OpeningBalance = 0, Receipts = 30, Issues = 7, Adjustments = 0, Reversals = 0, ClosingBalance = 23 }], TotalCount = 1 },
            Totals = new StoreMovementReportTotalsResult { Receipts = 30, Issues = 7, ClosingBalance = 23 }
        };

        /// <summary>Gets or sets the cards answered by GetSummaryAsync.</summary>
        public StoreStockSummaryResult Summary { get; set; } = new() { TotalItems = 124, LowStockItems = 6, OutOfStockItems = 8 };

        /// <summary>Gets or sets the options answered by GetItemOptionsAsync.</summary>
        public List<StoreStockItemOptionResult> Options { get; set; } = [new StoreStockItemOptionResult { Id = 5, Code = "R1", Name = "Wooden Rosary", Quantity = 4, UnitName = "Piece" }];

        /// <summary>Gets or sets the outcome answered by the postings.</summary>
        public StoreStockPostResult Outcome { get; set; } = new() { Result = (int)StoreSaveStatus.Done, MovementId = 11, QuantityBefore = 0, QuantityAfter = 10 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received, or null for the read that takes none.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the paging the last list was asked with (page number and page size).</summary>
        public (int PageNumber, int PageSize)? ListedPaging { get; private set; }

        /// <summary>Records a call, throws when asked to, and keeps the argument.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        public void Record(string name, object? argument)
        {
            Calls.Add(name);
            ReceivedArgument = argument;
            if (Throws)
            {
                throw new InvalidOperationException("The database is down.");
            }
        }

        /// <summary>Records GetBalanceAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<StoreStockBalanceResult>> GetBalanceAsync(StoreStockBalanceQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetBalanceAsync), query);
            ListedPaging = (query.PageNumber, query.PageSize);
            return Task.FromResult(BalancePage);
        }

        /// <summary>Records GetSummaryAsync.</summary>
        /// <returns>The configured cards.</returns>
        public Task<StoreStockSummaryResult> GetSummaryAsync()
        {
            Record(nameof(GetSummaryAsync), null);
            return Task.FromResult(Summary);
        }

        /// <summary>Records GetMovementsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<StoreStockMovementResult>> GetMovementsAsync(StoreStockMovementQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetMovementsAsync), query);
            ListedPaging = (query.PageNumber, query.PageSize);
            return Task.FromResult(MovementPage);
        }

        /// <summary>Records GetMovementReportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured report.</returns>
        public Task<StoreMovementReportResult> GetMovementReportAsync(StoreMovementReportQueryDTO query)
        {
            Record(nameof(GetMovementReportAsync), query);
            return Task.FromResult(Report);
        }

        /// <summary>Records GetLowStockAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<StoreStockBalanceResult>> GetLowStockAsync(StoreLowStockQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetLowStockAsync), query);
            ListedPaging = (query.PageNumber, query.PageSize);
            return Task.FromResult(BalancePage);
        }

        /// <summary>Records GetItemOptionsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured options.</returns>
        public Task<List<StoreStockItemOptionResult>> GetItemOptionsAsync(StoreStockItemOptionsQueryDTO query)
        {
            Record(nameof(GetItemOptionsAsync), query);
            return Task.FromResult(Options);
        }

        /// <summary>Records StockInAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreStockPostResult> StockInAsync(StoreStockInDTO input)
        {
            Record(nameof(StockInAsync), input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records StockOutAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreStockPostResult> StockOutAsync(StoreStockOutDTO input)
        {
            Record(nameof(StockOutAsync), input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records AdjustAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreStockPostResult> AdjustAsync(StoreAdjustmentDTO input)
        {
            Record(nameof(AdjustAsync), input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records ReverseAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreStockPostResult> ReverseAsync(StoreReversalDTO input)
        {
            Record(nameof(ReverseAsync), input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records StockInBulkAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreStockPostResult> StockInBulkAsync(StoreBulkStockInDTO input)
        {
            Record(nameof(StockInBulkAsync), input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records AdjustBulkAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreStockPostResult> AdjustBulkAsync(StoreBulkAdjustmentDTO input)
        {
            Record(nameof(AdjustBulkAsync), input);
            return Task.FromResult(Outcome);
        }
    }
}
