namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IStoreShopService: every method answers with the same configured ResultArgs and records its name and its argument.
    /// </summary>
    public sealed class FakeStoreShopService: IStoreShopService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received, or null for the methods that take none.</summary>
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

        /// <summary>Records GetShopOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetShopOptionsAsync()
        {
            return Record(nameof(GetShopOptionsAsync), null);
        }

        /// <summary>Records GetCartAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCartAsync()
        {
            return Record(nameof(GetCartAsync), null);
        }

        /// <summary>Records GetMyOrdersAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyOrdersAsync(StoreMyOrderQueryDTO query)
        {
            return Record(nameof(GetMyOrdersAsync), query);
        }

        /// <summary>Records GetMyOrderAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyOrderAsync(StoreOrderIdDTO input)
        {
            return Record(nameof(GetMyOrderAsync), input);
        }

        /// <summary>Records GetMyReceiptsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyReceiptsAsync(StoreMyReceiptQueryDTO query)
        {
            return Record(nameof(GetMyReceiptsAsync), query);
        }

        /// <summary>Records GetMyReceiptAsync.</summary>
        /// <param name="lookup">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyReceiptAsync(StoreSaleLookupDTO lookup)
        {
            return Record(nameof(GetMyReceiptAsync), lookup);
        }

        /// <summary>Records GetMyReturnsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyReturnsAsync(StoreMyReturnQueryDTO query)
        {
            return Record(nameof(GetMyReturnsAsync), query);
        }

        /// <summary>Records GetDeliveryFeeAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDeliveryFeeAsync(StoreDeliveryFeeQueryDTO query)
        {
            return Record(nameof(GetDeliveryFeeAsync), query);
        }

        /// <summary>Records GetDeliveryZonesAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDeliveryZonesAsync()
        {
            return Record(nameof(GetDeliveryZonesAsync), null);
        }

        /// <summary>Records SaveCartLineAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveCartLineAsync(StoreCartLineDTO input)
        {
            return Record(nameof(SaveCartLineAsync), input);
        }

        /// <summary>Records ClearCartAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ClearCartAsync()
        {
            return Record(nameof(ClearCartAsync), null);
        }

        /// <summary>Records PlaceOrderAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PlaceOrderAsync(StoreOrderPlaceDTO input)
        {
            return Record(nameof(PlaceOrderAsync), input);
        }

        /// <summary>Records CancelMyOrderAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CancelMyOrderAsync(StoreMyOrderCancelDTO input)
        {
            return Record(nameof(CancelMyOrderAsync), input);
        }
    }

    /// <summary>
    /// Hand-written fake of IStoreOrderService: every method answers with the same configured ResultArgs and records its name and its argument.
    /// </summary>
    public sealed class FakeStoreOrderService: IStoreOrderService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received, or null for the methods that take none.</summary>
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

        /// <summary>Records GetOrdersAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOrdersAsync(StoreOrderQueryDTO query)
        {
            return Record(nameof(GetOrdersAsync), query);
        }

        /// <summary>Records GetOrderAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOrderAsync(StoreOrderIdDTO input)
        {
            return Record(nameof(GetOrderAsync), input);
        }

        /// <summary>Records GetOrderSummaryAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOrderSummaryAsync()
        {
            return Record(nameof(GetOrderSummaryAsync), null);
        }

        /// <summary>Records ExportOrdersAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportOrdersAsync(StoreOrderQueryDTO query)
        {
            return Record(nameof(ExportOrdersAsync), query);
        }

        /// <summary>Records ChangeOrderStatusAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ChangeOrderStatusAsync(StoreOrderStatusDTO input)
        {
            return Record(nameof(ChangeOrderStatusAsync), input);
        }

        /// <summary>Records CompleteOrderAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CompleteOrderAsync(StoreOrderCompleteDTO input)
        {
            return Record(nameof(CompleteOrderAsync), input);
        }

        /// <summary>Records CancelOrderAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CancelOrderAsync(StoreOrderCancelDTO input)
        {
            return Record(nameof(CancelOrderAsync), input);
        }

        /// <summary>Records ExtendOrderAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExtendOrderAsync(StoreOrderExtendDTO input)
        {
            return Record(nameof(ExtendOrderAsync), input);
        }

        /// <summary>Records ExpireOrdersAsync.</summary>
        /// <param name="batch">The batch size.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExpireOrdersAsync(int batch)
        {
            return Record(nameof(ExpireOrdersAsync), batch);
        }
    }

    /// <summary>
    /// Hand-written fake of IStoreOrderSettingService: every method answers with the same configured ResultArgs and records its name and its argument.
    /// </summary>
    public sealed class FakeStoreOrderSettingService: IStoreOrderSettingService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received, or null for the read that takes none.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetOrderSettingsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOrderSettingsAsync()
        {
            Calls.Add(nameof(GetOrderSettingsAsync));
            LastArgument = null;
            return Task.FromResult(Answer);
        }

        /// <summary>Records SaveOrderSettingsAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveOrderSettingsAsync(StoreOrderSettingDTO input)
        {
            Calls.Add(nameof(SaveOrderSettingsAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }
    }
}
