namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IStoreShopRepository: every read answers a configured result and every write a configured outcome; it records the calls and the arguments and can throw
    /// on every call.
    /// </summary>
    public sealed class FakeStoreShopRepository: IStoreShopRepository
    {
        /// <summary>Gets or sets the options answered by GetOptionsAsync.</summary>
        public StoreShopOptionsResult Options { get; set; } = new() { OrderingEnabled = true, HasMemberProfile = true, ReservationHours = 48, MaxOpenOrders = 5, MaxLinesPerOrder = 30, TaxRate = 8.25m, Currency = "USD", StoreName = "Parish Store" };

        /// <summary>Gets or sets the cart answered by GetCartAsync.</summary>
        public StoreCartResult Cart { get; set; } = new() { Lines = [new StoreCartLineResult { CartLineId = 1, ItemId = 5, ItemName = "Wooden Rosary", Quantity = 2, UnitPrice = 10m, Available = 4, IsOrderable = true, LineSubtotal = 20m }], Totals = new StoreCartTotalsResult { Subtotal = 20m, TaxRate = 8.25m, TaxAmount = 1.65m, Total = 21.65m, LineCount = 1 } };

        /// <summary>Gets or sets the page answered by GetMyOrdersAsync.</summary>
        public PagedResult<StoreMyOrderRowResult> OrderPage { get; set; } = new() { Items = [new StoreMyOrderRowResult { OrderId = 7, OrderNumber = "O-000007", Status = 1, StatusName = "New", Total = 21.65m, UnitCount = 2 }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the order answered by GetMyOrderAsync, or null for an order that is not the member's.</summary>
        public StoreMyOrderDetailResult? Order { get; set; } = new() { Header = new StoreMyOrderHeaderResult { OrderId = 7, OrderNumber = "O-000007", CanCancel = true } };

        /// <summary>Gets or sets the page answered by GetMyReceiptsAsync.</summary>
        public PagedResult<StoreMyReceiptRowResult> ReceiptPage { get; set; } = new() { Items = [new StoreMyReceiptRowResult { SaleId = 3, ReceiptNumber = "R-000003", Total = 21.65m, Status = 1 }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the receipt answered by GetMyReceiptAsync, or null for a sale that is not the member's.</summary>
        public StoreSaleDetailResult? Receipt { get; set; } = new() { Header = new StoreSaleHeaderResult { SaleId = 3, ReceiptNumber = "R-000003" } };

        /// <summary>Gets or sets the page answered by GetMyReturnsAsync.</summary>
        public PagedResult<StoreReturnBaseResult> ReturnPage { get; set; } = new() { Items = [new StoreReturnBaseResult { ReturnId = 2, ReturnNumber = "RT-000002", SaleId = 3, ReceiptNumber = "R-000003", RefundAmount = 10m }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the outcome answered by SaveCartLineAsync.</summary>
        public StoreCartOutcomeResult CartOutcome { get; set; } = new() { Result = (int)StoreSaveStatus.Done, LineCount = 1 };

        /// <summary>Gets or sets the outcome answered by PlaceOrderAsync.</summary>
        public StoreOrderPlaceOutcomeResult PlaceOutcome { get; set; } = new() { Result = (int)StoreSaveStatus.Done, OrderId = 7, OrderNumber = "O-000007", Total = 21.65m, ExpiresAt = new DateTime(2026, 11, 28, 10, 0, 0, DateTimeKind.Utc) };

        /// <summary>Gets or sets the outcome answered by ClearCartAsync and CancelMyOrderAsync.</summary>
        public StoreOutcomeResult Outcome { get; set; } = new() { Result = (int)StoreSaveStatus.Done };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received, or null for the methods that take none.</summary>
        public object? ReceivedArgument { get; private set; }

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

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured options.</returns>
        public Task<StoreShopOptionsResult> GetOptionsAsync()
        {
            Record(nameof(GetOptionsAsync), null);
            return Task.FromResult(Options);
        }

        /// <summary>Records GetCartAsync.</summary>
        /// <returns>The configured cart.</returns>
        public Task<StoreCartResult> GetCartAsync()
        {
            Record(nameof(GetCartAsync), null);
            return Task.FromResult(Cart);
        }

        /// <summary>Records GetMyOrdersAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<StoreMyOrderRowResult>> GetMyOrdersAsync(StoreMyOrderQueryDTO query)
        {
            Record(nameof(GetMyOrdersAsync), query);
            return Task.FromResult(OrderPage);
        }

        /// <summary>Records GetMyOrderAsync.</summary>
        /// <param name="input">The order identifier.</param>
        /// <returns>The configured order.</returns>
        public Task<StoreMyOrderDetailResult?> GetMyOrderAsync(StoreOrderIdDTO input)
        {
            Record(nameof(GetMyOrderAsync), input);
            return Task.FromResult(Order);
        }

        /// <summary>Records GetMyReceiptsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<StoreMyReceiptRowResult>> GetMyReceiptsAsync(StoreMyReceiptQueryDTO query)
        {
            Record(nameof(GetMyReceiptsAsync), query);
            return Task.FromResult(ReceiptPage);
        }

        /// <summary>Records GetMyReceiptAsync.</summary>
        /// <param name="lookup">The lookup.</param>
        /// <returns>The configured receipt.</returns>
        public Task<StoreSaleDetailResult?> GetMyReceiptAsync(StoreSaleLookupDTO lookup)
        {
            Record(nameof(GetMyReceiptAsync), lookup);
            return Task.FromResult(Receipt);
        }

        /// <summary>Records GetMyReturnsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<StoreReturnBaseResult>> GetMyReturnsAsync(StoreMyReturnQueryDTO query)
        {
            Record(nameof(GetMyReturnsAsync), query);
            return Task.FromResult(ReturnPage);
        }

        /// <summary>Gets or sets the fee answered by GetDeliveryFeeAsync.</summary>
        public StoreDeliveryFeeResult Fee { get; set; } = new() { Result = (int)StoreSaveStatus.Done, ZoneId = 3, ZoneName = "Local", ZoneFee = 5m, DeliveryFee = 5m, IsFree = false, Subtotal = 20m, TaxAmount = 1.65m, Total = 26.65m };

        /// <summary>Gets or sets the zones answered by GetDeliveryZonesAsync.</summary>
        public List<StoreDeliveryZoneBaseResult> Zones { get; set; } = [new StoreDeliveryZoneBaseResult { ZoneId = 3, Name = "Local", ZipPrefixes = "770,771", Fee = 5m }];

        /// <summary>Records GetDeliveryFeeAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured fee.</returns>
        public Task<StoreDeliveryFeeResult> GetDeliveryFeeAsync(StoreDeliveryFeeQueryDTO query)
        {
            Record(nameof(GetDeliveryFeeAsync), query);
            return Task.FromResult(Fee);
        }

        /// <summary>Records GetDeliveryZonesAsync.</summary>
        /// <returns>The configured zones.</returns>
        public Task<List<StoreDeliveryZoneBaseResult>> GetDeliveryZonesAsync()
        {
            Record(nameof(GetDeliveryZonesAsync), null);
            return Task.FromResult(Zones);
        }

        /// <summary>Records SaveCartLineAsync.</summary>
        /// <param name="input">The cart line.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreCartOutcomeResult> SaveCartLineAsync(StoreCartLineDTO input)
        {
            Record(nameof(SaveCartLineAsync), input);
            return Task.FromResult(CartOutcome);
        }

        /// <summary>Records ClearCartAsync.</summary>
        /// <returns>The configured outcome.</returns>
        public Task<StoreCartOutcomeResult> ClearCartAsync()
        {
            Record(nameof(ClearCartAsync), null);
            return Task.FromResult(new StoreCartOutcomeResult { Result = Outcome.Result });
        }

        /// <summary>Records PlaceOrderAsync.</summary>
        /// <param name="input">The order.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreOrderPlaceOutcomeResult> PlaceOrderAsync(StoreOrderPlaceDTO input)
        {
            Record(nameof(PlaceOrderAsync), input);
            return Task.FromResult(PlaceOutcome);
        }

        /// <summary>Records CancelMyOrderAsync.</summary>
        /// <param name="input">The cancellation.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreOutcomeResult> CancelMyOrderAsync(StoreMyOrderCancelDTO input)
        {
            Record(nameof(CancelMyOrderAsync), input);
            return Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IStoreOrderRepository: every read answers a configured result and every write a configured outcome; it records the calls, the arguments and the
    /// notifications and can throw on every call, or on the notifications only.
    /// </summary>
    public sealed class FakeStoreOrderRepository: IStoreOrderRepository
    {
        /// <summary>Gets or sets the page answered by GetOrdersAsync.</summary>
        public PagedResult<StoreOrderRowResult> OrderPage { get; set; } = new()
        {
            Items = [new StoreOrderRowResult { OrderId = 7, OrderNumber = "O-000007", Status = 1, StatusName = "New", MemberId = 3, MemberName = "Mary Smith", Total = 21.65m, UnitCount = 2, CreatedAt = new DateTime(2026, 11, 26, 9, 0, 0, DateTimeKind.Utc), ExpiresAt = new DateTime(2026, 11, 28, 9, 0, 0, DateTimeKind.Utc) }],
            TotalCount = 1,
            PageNumber = 1,
            PageSize = 10
        };

        /// <summary>Gets or sets the order answered by GetOrderAsync, or null for an order that is not the parish's.</summary>
        public StoreOrderDetailResult? Order { get; set; } = new() { Header = new StoreOrderOfficeHeaderResult { OrderId = 7, OrderNumber = "O-000007", MemberId = 3, MemberName = "Mary Smith" } };

        /// <summary>Gets or sets the cards answered by GetSummaryAsync.</summary>
        public StoreOrderSummaryResult Summary { get; set; } = new() { NewCount = 2, ConfirmedCount = 1, OpenCount = 3, ExpiringSoonCount = 1 };

        /// <summary>Gets or sets the outcome answered by ChangeStatusAsync.</summary>
        public StoreOrderChangeOutcomeResult StatusOutcome { get; set; } = new() { Result = (int)StoreSaveStatus.Done, OrderId = 7, OrderNumber = "O-000007", MemberId = 3, MemberUserId = 31, Status = StoreLimits.OrderStatusConfirmed };

        /// <summary>Gets or sets the outcome answered by CancelAsync.</summary>
        public StoreOrderChangeOutcomeResult CancelOutcome { get; set; } = new() { Result = (int)StoreSaveStatus.Done, OrderId = 7, OrderNumber = "O-000007", MemberId = 3, MemberUserId = 31 };

        /// <summary>Gets or sets the outcome answered by CompleteAsync.</summary>
        public StoreOrderCompleteOutcomeResult CompleteOutcome { get; set; } = new() { Result = (int)StoreSaveStatus.Done, OrderId = 7, SaleId = 9, ReceiptNumber = "R-000009", Total = 21.65m, ChangeDue = 3.35m, OrderNumber = "O-000007" };

        /// <summary>Gets or sets the outcome answered by ExtendAsync.</summary>
        public StoreOrderExtendOutcomeResult ExtendOutcome { get; set; } = new() { Result = (int)StoreSaveStatus.Done, OrderId = 7, ExpiresAt = new DateTime(2026, 11, 29, 9, 0, 0, DateTimeKind.Utc) };

        /// <summary>Gets or sets the answer of ExpireAsync.</summary>
        public StoreOrderExpireResult Expired { get; set; } = new()
        {
            Expired = 2,
            Orders = [new StoreExpiredOrderResult { OrderId = 7, ParishId = 12, MemberId = 3, MemberUserId = 31, OrderNumber = "O-000007" }, new StoreExpiredOrderResult { OrderId = 8, ParishId = 12, MemberId = 4, MemberUserId = null, OrderNumber = "O-000008" }]
        };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets or sets a value indicating whether only the notifications throw.</summary>
        public bool NotifyThrows { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received, or null for the methods that take none.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the paging the last list was asked with (page number and page size).</summary>
        public (int PageNumber, int PageSize)? ListedPaging { get; private set; }

        /// <summary>Gets the notifications written, in order.</summary>
        public List<StoreOrderNotificationDTO> Notifications { get; } = [];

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

        /// <summary>Records GetOrdersAsync and keeps the paging.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<StoreOrderRowResult>> GetOrdersAsync(StoreOrderQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetOrdersAsync), query);
            ListedPaging = (query.PageNumber, query.PageSize);
            return Task.FromResult(OrderPage);
        }

        /// <summary>Records GetOrderAsync.</summary>
        /// <param name="input">The order identifier.</param>
        /// <returns>The configured order.</returns>
        public Task<StoreOrderDetailResult?> GetOrderAsync(StoreOrderIdDTO input)
        {
            Record(nameof(GetOrderAsync), input);
            return Task.FromResult(Order);
        }

        /// <summary>Records GetSummaryAsync.</summary>
        /// <returns>The configured cards.</returns>
        public Task<StoreOrderSummaryResult> GetSummaryAsync()
        {
            Record(nameof(GetSummaryAsync), null);
            return Task.FromResult(Summary);
        }

        /// <summary>Records ChangeStatusAsync.</summary>
        /// <param name="input">The status change.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreOrderChangeOutcomeResult> ChangeStatusAsync(StoreOrderStatusDTO input)
        {
            Record(nameof(ChangeStatusAsync), input);
            return Task.FromResult(StatusOutcome);
        }

        /// <summary>Records CompleteAsync.</summary>
        /// <param name="input">The completion.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreOrderCompleteOutcomeResult> CompleteAsync(StoreOrderCompleteDTO input)
        {
            Record(nameof(CompleteAsync), input);
            return Task.FromResult(CompleteOutcome);
        }

        /// <summary>Records CancelAsync.</summary>
        /// <param name="input">The cancellation.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreOrderChangeOutcomeResult> CancelAsync(StoreOrderCancelDTO input)
        {
            Record(nameof(CancelAsync), input);
            return Task.FromResult(CancelOutcome);
        }

        /// <summary>Records ExtendAsync.</summary>
        /// <param name="input">The extension.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreOrderExtendOutcomeResult> ExtendAsync(StoreOrderExtendDTO input)
        {
            Record(nameof(ExtendAsync), input);
            return Task.FromResult(ExtendOutcome);
        }

        /// <summary>Records ExpireAsync.</summary>
        /// <param name="batch">The batch size.</param>
        /// <returns>The configured answer.</returns>
        public Task<StoreOrderExpireResult> ExpireAsync(int batch)
        {
            Record(nameof(ExpireAsync), batch);
            return Task.FromResult(Expired);
        }

        /// <summary>Records NotifyAsync, keeps the notifications and throws when asked to.</summary>
        /// <param name="notifications">The notifications.</param>
        /// <returns>The number of notifications.</returns>
        public Task<int> NotifyAsync(IReadOnlyList<StoreOrderNotificationDTO> notifications)
        {
            ArgumentNullException.ThrowIfNull(notifications);
            Calls.Add(nameof(NotifyAsync));
            if (NotifyThrows)
            {
                throw new InvalidOperationException("notification table down");
            }

            Notifications.AddRange(notifications);
            return Task.FromResult(notifications.Count);
        }
    }

    /// <summary>
    /// Hand-written fake of IStoreOrderSettingRepository: answers a configured result, records the calls and the argument and can throw.
    /// </summary>
    public sealed class FakeStoreOrderSettingRepository: IStoreOrderSettingRepository
    {
        /// <summary>Gets or sets the settings answered by GetAsync.</summary>
        public StoreOrderSettingResult Settings { get; set; } = new() { OrderingEnabled = false, ReservationHours = 48, MaxOpenOrdersPerMember = 5, MaxLinesPerOrder = 30 };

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
        public Task<StoreOrderSettingResult> GetAsync()
        {
            Calls.Add(nameof(GetAsync));
            if (Throws)
            {
                throw new InvalidOperationException("database down");
            }

            return Task.FromResult(Settings);
        }

        /// <summary>Records SaveAsync and throws when asked to.</summary>
        /// <param name="input">The settings.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreOutcomeResult> SaveAsync(StoreOrderSettingDTO input)
        {
            Calls.Add(nameof(SaveAsync));
            ReceivedArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("database down");
            }

            return Task.FromResult(Outcome);
        }
    }
}
