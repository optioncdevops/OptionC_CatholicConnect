namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IStoreSaleRepository: every read answers a configured result and the sale a configured outcome; it records the calls and the arguments and can throw on
    /// every call.
    /// </summary>
    public sealed class FakeStoreSaleRepository: IStoreSaleRepository
    {
        /// <summary>Gets or sets the page answered by GetSalesAsync.</summary>
        public PagedResult<StoreSaleRowResult> SalePage { get; set; } = new()
        {
            Items = [new StoreSaleRowResult { SaleId = 1, ReceiptNumber = "R-000001", SaleDate = new DateTime(2026, 11, 20), CustomerName = "Walk In", Subtotal = 20m, DiscountAmount = 2m, TaxAmount = 1.5m, Total = 19.5m, Status = 1, ItemCount = 2, PaymentMethods = "Cash" }],
            TotalCount = 1,
            PageNumber = 1,
            PageSize = 10
        };

        /// <summary>Gets or sets the sale answered by GetSaleAsync, or null for a sale that is not found.</summary>
        public StoreSaleDetailResult? Sale { get; set; } = new() { Header = new StoreSaleHeaderResult { SaleId = 1, ReceiptNumber = "R-000001", Total = 19.5m } };

        /// <summary>Gets or sets the cards answered by GetSummaryAsync.</summary>
        public StoreSalesSummaryResult Summary { get; set; } = new() { SalesCount = 4, GrossSales = 80m, TotalSales = 78m, NetSales = 70m };

        /// <summary>Gets or sets the options answered by GetOptionsAsync.</summary>
        public StoreSaleOptionsResult Options { get; set; } = new() { TaxRate = 8.25m, Currency = "USD", ReceiptPrefix = "R", CanDiscountAny = true, MaxDiscountPercent = 100m, StoreName = "Parish Store", IsEnabled = true };

        /// <summary>Gets or sets the items answered by GetItemsAsync.</summary>
        public List<StoreSaleItemResult> Items { get; set; } = [new StoreSaleItemResult { ItemId = 5, Code = "R1", Name = "Wooden Rosary", CategoryName = "Devotional Items", Price = 10m, Quantity = 4, UnitName = "Piece" }];

        /// <summary>Gets or sets the members answered by GetMembersAsync.</summary>
        public List<StoreSaleMemberResult> Members { get; set; } = [new StoreSaleMemberResult { MemberId = 3, FullName = "Mary Smith" }];

        /// <summary>Gets or sets the outcome answered by SaveSaleAsync.</summary>
        public StoreSaleOutcomeResult Outcome { get; set; } = new() { Result = (int)StoreSaveStatus.Done, SaleId = 1, ReceiptNumber = "R-000001", Total = 19.5m, ChangeDue = 0.5m };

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
                throw new InvalidOperationException("database down");
            }
        }

        /// <summary>Records GetSalesAsync and keeps the paging.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<StoreSaleRowResult>> GetSalesAsync(StoreSaleQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetSalesAsync), query);
            ListedPaging = (query.PageNumber, query.PageSize);
            return Task.FromResult(SalePage);
        }

        /// <summary>Records GetSaleAsync.</summary>
        /// <param name="lookup">The lookup.</param>
        /// <returns>The configured sale.</returns>
        public Task<StoreSaleDetailResult?> GetSaleAsync(StoreSaleLookupDTO lookup)
        {
            Record(nameof(GetSaleAsync), lookup);
            return Task.FromResult(Sale);
        }

        /// <summary>Records GetSummaryAsync.</summary>
        /// <param name="query">The period.</param>
        /// <returns>The configured cards.</returns>
        public Task<StoreSalesSummaryResult> GetSummaryAsync(StoreSalesPeriodQueryDTO query)
        {
            Record(nameof(GetSummaryAsync), query);
            return Task.FromResult(Summary);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured options.</returns>
        public Task<StoreSaleOptionsResult> GetOptionsAsync()
        {
            Record(nameof(GetOptionsAsync), null);
            return Task.FromResult(Options);
        }

        /// <summary>Records GetItemsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured items.</returns>
        public Task<List<StoreSaleItemResult>> GetItemsAsync(StoreSaleItemQueryDTO query)
        {
            Record(nameof(GetItemsAsync), query);
            return Task.FromResult(Items);
        }

        /// <summary>Records GetMembersAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured members.</returns>
        public Task<List<StoreSaleMemberResult>> GetMembersAsync(StoreSaleMemberQueryDTO query)
        {
            Record(nameof(GetMembersAsync), query);
            return Task.FromResult(Members);
        }

        /// <summary>Records SaveSaleAsync.</summary>
        /// <param name="input">The sale.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreSaleOutcomeResult> SaveSaleAsync(StoreSaleDTO input)
        {
            Record(nameof(SaveSaleAsync), input);
            return Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IStoreSaleSettingRepository: answers a configured result, records the calls and the argument and can throw.
    /// </summary>
    public sealed class FakeStoreSaleSettingRepository: IStoreSaleSettingRepository
    {
        /// <summary>Gets or sets the settings answered by GetAsync.</summary>
        public StoreSalesSettingResult Settings { get; set; } = new() { TaxRate = 8.25m, ReceiptPrefix = "R", ReturnPeriodDays = 30, StaffMaxDiscountPercent = 10m, Currency = "USD" };

        /// <summary>Gets or sets the outcome answered by SaveAsync.</summary>
        public StoreOutcomeResult Outcome { get; set; } = new() { Result = (int)StoreSaveStatus.Done };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records GetAsync and throws when asked to.</summary>
        /// <returns>The configured settings.</returns>
        public Task<StoreSalesSettingResult> GetAsync()
        {
            Calls.Add(nameof(GetAsync));
            return Throws ? throw new InvalidOperationException("database down") : Task.FromResult(Settings);
        }

        /// <summary>Records SaveAsync and throws when asked to.</summary>
        /// <param name="input">The settings.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreOutcomeResult> SaveAsync(StoreSalesSettingDTO input)
        {
            Calls.Add(nameof(SaveAsync));
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("database down") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IStoreReturnRepository: every read answers a configured result and the return a configured outcome; it records the calls and the arguments and can throw.
    /// </summary>
    public sealed class FakeStoreReturnRepository: IStoreReturnRepository
    {
        /// <summary>Gets or sets the list answered by GetReturnsAsync.</summary>
        public StoreReturnListResult List { get; set; } = new()
        {
            Page = new PagedResult<StoreReturnRowResult>
            {
                Items = [new StoreReturnRowResult { ReturnId = 1, ReturnNumber = "RT-000001", ReturnDate = new DateTime(2026, 11, 21), SaleId = 1, ReceiptNumber = "R-000001", Reason = "Wrong item", RefundMethod = 1, RefundMethodName = "Cash", RefundAmount = 9.75m, UnitCount = 1 }],
                TotalCount = 1,
                PageNumber = 1,
                PageSize = 10
            },
            Totals = new StoreReturnTotalsResult { TotalCount = 1, RefundTotal = 9.75m }
        };

        /// <summary>Gets or sets the return answered by GetReturnAsync, or null for a return that is not found.</summary>
        public StoreReturnDetailResult? Detail { get; set; } = new() { Header = new StoreReturnHeaderResult { ReturnId = 1, ReturnNumber = "RT-000001" } };

        /// <summary>Gets or sets the outcome answered by SaveReturnAsync.</summary>
        public StoreReturnOutcomeResult Outcome { get; set; } = new() { Result = (int)StoreSaveStatus.Done, ReturnId = 1, ReturnNumber = "RT-000001", RefundAmount = 9.75m };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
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
                throw new InvalidOperationException("database down");
            }
        }

        /// <summary>Records GetReturnsAsync and keeps the paging.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured list.</returns>
        public Task<StoreReturnListResult> GetReturnsAsync(StoreReturnQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetReturnsAsync), query);
            ListedPaging = (query.PageNumber, query.PageSize);
            return Task.FromResult(List);
        }

        /// <summary>Records GetReturnAsync.</summary>
        /// <param name="input">The return.</param>
        /// <returns>The configured return.</returns>
        public Task<StoreReturnDetailResult?> GetReturnAsync(StoreReturnIdDTO input)
        {
            Record(nameof(GetReturnAsync), input);
            return Task.FromResult(Detail);
        }

        /// <summary>Records SaveReturnAsync.</summary>
        /// <param name="input">The return.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreReturnOutcomeResult> SaveReturnAsync(StoreReturnDTO input)
        {
            Record(nameof(SaveReturnAsync), input);
            return Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IStoreSalesReportRepository: every read answers a configured report; it records the calls and the arguments and can throw.
    /// </summary>
    public sealed class FakeStoreSalesReportRepository: IStoreSalesReportRepository
    {
        /// <summary>Gets or sets the report answered by GetDailyAsync.</summary>
        public StoreDailySalesReportResult Daily { get; set; } = new()
        {
            Page = new PagedResult<StoreDailySalesRowResult>
            {
                Items = [new StoreDailySalesRowResult { ReportDate = new DateTime(2026, 11, 20), SalesCount = 3, Subtotal = 60m, Discount = 5m, Tax = 4m, Total = 59m, ReturnsCount = 1, ReturnsAmount = 9m, NetSales = 50m }],
                TotalCount = 1
            },
            Totals = new StoreDailySalesTotalsResult { SalesCount = 3, Subtotal = 60m, Discount = 5m, Tax = 4m, Total = 59m, ReturnsCount = 1, ReturnsAmount = 9m, NetSales = 50m }
        };

        /// <summary>Gets or sets the report answered by GetItemsAsync.</summary>
        public StoreItemSalesReportResult Items { get; set; } = new()
        {
            Page = new PagedResult<StoreItemSalesRowResult>
            {
                Items = [new StoreItemSalesRowResult { ItemId = 5, ItemCode = "R1", ItemName = "Wooden Rosary", CategoryName = "Devotional Items", QuantitySold = 6, QuantityReturned = 1, NetQuantity = 5, GrossAmount = 60m, RefundedAmount = 10m, NetAmount = 50m }],
                TotalCount = 1
            },
            Totals = new StoreItemSalesTotalsResult { TotalItems = 1, QuantitySold = 6, QuantityReturned = 1, GrossAmount = 60m, RefundedAmount = 10m, NetAmount = 50m }
        };

        /// <summary>Gets or sets the summary answered by GetPaymentsAsync.</summary>
        public StorePaymentSummaryResult Payments { get; set; } = new()
        {
            Rows = [new StorePaymentMethodRowResult { Method = 1, MethodName = "Cash", PaymentsCount = 3, Received = 50m, RefundsCount = 1, Refunds = 9m, Net = 41m }],
            Totals = new StorePaymentTotalsResult { PaymentsCount = 3, Received = 50m, RefundsCount = 1, Refunds = 9m, Net = 41m }
        };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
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
                throw new InvalidOperationException("database down");
            }
        }

        /// <summary>Records GetDailyAsync and keeps the paging.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured report.</returns>
        public Task<StoreDailySalesReportResult> GetDailyAsync(StoreDailySalesQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetDailyAsync), query);
            ListedPaging = (query.PageNumber, query.PageSize);
            return Task.FromResult(Daily);
        }

        /// <summary>Records GetItemsAsync and keeps the paging.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured report.</returns>
        public Task<StoreItemSalesReportResult> GetItemsAsync(StoreItemSalesQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetItemsAsync), query);
            ListedPaging = (query.PageNumber, query.PageSize);
            return Task.FromResult(Items);
        }

        /// <summary>Records GetPaymentsAsync.</summary>
        /// <param name="query">The period.</param>
        /// <returns>The configured summary.</returns>
        public Task<StorePaymentSummaryResult> GetPaymentsAsync(StoreSalesPeriodQueryDTO query)
        {
            Record(nameof(GetPaymentsAsync), query);
            return Task.FromResult(Payments);
        }
    }
}
