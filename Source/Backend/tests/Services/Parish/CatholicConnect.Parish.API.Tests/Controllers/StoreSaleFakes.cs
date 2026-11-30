namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IStoreSaleService: every method answers with the same configured ResultArgs and records its name and its argument.
    /// </summary>
    public sealed class FakeStoreSaleService: IStoreSaleService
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

        /// <summary>Records GetSalesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSalesAsync(StoreSaleQueryDTO query)
        {
            return Record(nameof(GetSalesAsync), query);
        }

        /// <summary>Records GetSaleAsync.</summary>
        /// <param name="lookup">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSaleAsync(StoreSaleLookupDTO lookup)
        {
            return Record(nameof(GetSaleAsync), lookup);
        }

        /// <summary>Records GetSalesSummaryAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSalesSummaryAsync(StoreSalesPeriodQueryDTO query)
        {
            return Record(nameof(GetSalesSummaryAsync), query);
        }

        /// <summary>Records GetSaleOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSaleOptionsAsync()
        {
            return Record(nameof(GetSaleOptionsAsync), null);
        }

        /// <summary>Records SearchSaleItemsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SearchSaleItemsAsync(StoreSaleItemQueryDTO query)
        {
            return Record(nameof(SearchSaleItemsAsync), query);
        }

        /// <summary>Records SearchSaleMembersAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SearchSaleMembersAsync(StoreSaleMemberQueryDTO query)
        {
            return Record(nameof(SearchSaleMembersAsync), query);
        }

        /// <summary>Records ExportSalesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportSalesAsync(StoreSaleQueryDTO query)
        {
            return Record(nameof(ExportSalesAsync), query);
        }

        /// <summary>Records SaveSaleAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveSaleAsync(StoreSaleDTO input)
        {
            return Record(nameof(SaveSaleAsync), input);
        }
    }

    /// <summary>
    /// Hand-written fake of IStoreSaleSettingService: every method answers with the same configured ResultArgs and records its name and its argument.
    /// </summary>
    public sealed class FakeStoreSaleSettingService: IStoreSaleSettingService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received, or null for the read that takes none.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetSalesSettingsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSalesSettingsAsync()
        {
            Calls.Add(nameof(GetSalesSettingsAsync));
            LastArgument = null;
            return Task.FromResult(Answer);
        }

        /// <summary>Records SaveSalesSettingsAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveSalesSettingsAsync(StoreSalesSettingDTO input)
        {
            Calls.Add(nameof(SaveSalesSettingsAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of IStoreReturnService: every method answers with the same configured ResultArgs and records its name and its argument.
    /// </summary>
    public sealed class FakeStoreReturnService: IStoreReturnService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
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

        /// <summary>Records GetReturnsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetReturnsAsync(StoreReturnQueryDTO query)
        {
            return Record(nameof(GetReturnsAsync), query);
        }

        /// <summary>Records GetReturnAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetReturnAsync(StoreReturnIdDTO input)
        {
            return Record(nameof(GetReturnAsync), input);
        }

        /// <summary>Records GetSaleForReturnAsync.</summary>
        /// <param name="lookup">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSaleForReturnAsync(StoreSaleLookupDTO lookup)
        {
            return Record(nameof(GetSaleForReturnAsync), lookup);
        }

        /// <summary>Records ExportReturnsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportReturnsAsync(StoreReturnQueryDTO query)
        {
            return Record(nameof(ExportReturnsAsync), query);
        }

        /// <summary>Records SaveReturnAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveReturnAsync(StoreReturnDTO input)
        {
            return Record(nameof(SaveReturnAsync), input);
        }
    }

    /// <summary>
    /// Hand-written fake of IStoreSalesReportService: every method answers with the same configured ResultArgs and records its name and its argument.
    /// </summary>
    public sealed class FakeStoreSalesReportService: IStoreSalesReportService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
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

        /// <summary>Records GetDailySalesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDailySalesAsync(StoreDailySalesQueryDTO query)
        {
            return Record(nameof(GetDailySalesAsync), query);
        }

        /// <summary>Records GetItemSalesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetItemSalesAsync(StoreItemSalesQueryDTO query)
        {
            return Record(nameof(GetItemSalesAsync), query);
        }

        /// <summary>Records GetPaymentSummaryAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPaymentSummaryAsync(StoreSalesPeriodQueryDTO query)
        {
            return Record(nameof(GetPaymentSummaryAsync), query);
        }

        /// <summary>Records ExportDailySalesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportDailySalesAsync(StoreDailySalesQueryDTO query)
        {
            return Record(nameof(ExportDailySalesAsync), query);
        }

        /// <summary>Records ExportItemSalesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportItemSalesAsync(StoreItemSalesQueryDTO query)
        {
            return Record(nameof(ExportItemSalesAsync), query);
        }

        /// <summary>Records ExportPaymentSummaryAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportPaymentSummaryAsync(StoreSalesPeriodQueryDTO query)
        {
            return Record(nameof(ExportPaymentSummaryAsync), query);
        }
    }
}
