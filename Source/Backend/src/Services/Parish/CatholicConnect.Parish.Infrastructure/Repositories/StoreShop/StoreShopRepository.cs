namespace CatholicConnect.Parish.Infrastructure.Repositories.StoreShop
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IStoreShopRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_StoreShop_Manage through IDapperHandler with the parish and the user of UserContextData; the procedure finds the member from the user and scopes every row to
    ///   the parish and that member; only Result DTOs leave this layer.
    /// </summary>
    public class StoreShopRepository(IDapperHandler dapperHandler, UserContextData userContext): IStoreShopRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the shop options of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: Decide what the shop pages show: ordering on or off, the member profile, the hold time, the limits, the tax and the number of cart lines.
        /// Request Flow: IStoreShopService.GetShopOptionsAsync() -> IStoreShopRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Reads the order settings of the parish and the member linked to the signed-in user, then the payment options (ActionId DefaultNumber.Fourteen: online payment available, pay at pickup, hold minutes).
        /// Repository Interaction: Runs StoredProcedure.StoreShopManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The options.
        /// </remarks>
        /// <returns>The options.</returns>
        public async Task<StoreShopOptionsResult> GetOptionsAsync()
        {
            var options = await dapperHandler.QuerySingleAsync<StoreShopOptionsResult>(StoredProcedure.StoreShopManage, Scope(DefaultNumber.One), CommandType.StoredProcedure);
            var payment = await dapperHandler.QuerySingleAsync<StoreShopOptionsResult>(StoredProcedure.StoreShopManage, Scope(DefaultNumber.Fourteen), CommandType.StoredProcedure);
            options.OnlinePaymentAvailable = payment.OnlinePaymentAvailable;
            options.AllowPayAtPickup = payment.AllowPayAtPickup;
            options.PaymentHoldMinutes = payment.PaymentHoldMinutes;
            return options;
        }

        /// <summary>
        /// Reads the cart of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the My Cart tab.
        /// Request Flow: IStoreShopService.GetCartAsync() -> IStoreShopRepository.GetCartAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The lines with the current price and available stock, the problem of each line and the totals with the tax of the store.
        /// Repository Interaction: Runs StoredProcedure.StoreShopManage with ActionId DefaultNumber.Two through IDapperHandler.QueryMultipleAsync (the lines, the totals).
        /// Response Details: The lines and the totals.
        /// </remarks>
        /// <returns>The cart.</returns>
        public async Task<StoreCartResult> GetCartAsync()
        {
            var cart = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreShopManage, Scope(DefaultNumber.Two), async grid => new StoreCartResult
            {
                Lines = [.. await grid.ReadAsync<StoreCartLineResult>()],
                Totals = await grid.ReadSingleAsync<StoreCartTotalsResult>()
            }, CommandType.StoredProcedure);
            return cart;
        }

        /// <summary>
        /// Reads one page of the orders of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the My Orders tab.
        /// Request Flow: IStoreShopService.GetMyOrdersAsync() -> IStoreShopRepository.GetMyOrdersAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Only the orders of the signed-in member, filtered, searched, sorted and paged in SQL.
        /// Repository Interaction: Runs StoredProcedure.StoreShopManage with ActionId DefaultNumber.Six through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of StoreMyOrderRowResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the status filter.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<StoreMyOrderRowResult>> GetMyOrdersAsync(StoreMyOrderQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Six);
            parameters.Add(Params.StoreOrder.OrderStatus, query.OrderStatus, DbType.Byte);
            StoreInventoryRepository.AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreShopManage, parameters, async grid => new PagedResult<StoreMyOrderRowResult>
            {
                Items = [.. await grid.ReadAsync<StoreMyOrderRowResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one order of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The order details of the My Orders tab.
        /// Request Flow: IStoreShopService.GetMyOrderAsync() -> IStoreShopRepository.GetMyOrderAsync() -> SQL Server.
        /// Validation Details: None; the identifier DTO was validated before the action ran.
        /// Business Logic: The order only when it is the signed-in member's own.
        /// Repository Interaction: Runs StoredProcedure.StoreShopManage with ActionId DefaultNumber.Seven through IDapperHandler.QueryMultipleAsync (the header, the lines, the history, the member's own delivery block of a delivery order).
        /// Response Details: The detail, or null when the member has no such order.
        /// </remarks>
        /// <param name="input">The order identifier.</param>
        /// <returns>The order, or null.</returns>
        public async Task<StoreMyOrderDetailResult?> GetMyOrderAsync(StoreOrderIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Seven);
            parameters.Add(Params.StoreOrder.OrderId, input.OrderId, DbType.Int64);
            var order = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreShopManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<StoreMyOrderHeaderResult>();
                return header is null ? null : new StoreMyOrderDetailResult
                {
                    Header = header,
                    Lines = [.. await grid.ReadAsync<StoreOrderLineResult>()],
                    History = [.. await grid.ReadAsync<StoreOrderHistoryResult>()],
                    Delivery = await grid.ReadFirstOrDefaultAsync<StoreDeliveryAddressResult>()
                };
            }, CommandType.StoredProcedure);
            return order;
        }

        /// <summary>
        /// Reads one page of the receipts of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the My Receipts tab.
        /// Request Flow: IStoreShopService.GetMyReceiptsAsync() -> IStoreShopRepository.GetMyReceiptsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Only the sales of which the signed-in member is the buyer.
        /// Repository Interaction: Runs StoredProcedure.StoreShopManage with ActionId DefaultNumber.Nine through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of StoreMyReceiptRowResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<StoreMyReceiptRowResult>> GetMyReceiptsAsync(StoreMyReceiptQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Nine);
            StoreInventoryRepository.AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreShopManage, parameters, async grid => new PagedResult<StoreMyReceiptRowResult>
            {
                Items = [.. await grid.ReadAsync<StoreMyReceiptRowResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one receipt of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The receipt view and print of the My Receipts tab.
        /// Request Flow: IStoreShopService.GetMyReceiptAsync() -> IStoreShopRepository.GetMyReceiptAsync() -> SQL Server.
        /// Validation Details: None; the lookup DTO was validated before the action ran.
        /// Business Logic: The sale only when its buyer is the signed-in member.
        /// Repository Interaction: Runs StoredProcedure.StoreShopManage with ActionId DefaultNumber.Ten through IDapperHandler.QueryMultipleAsync (the header, the lines, the payments, the returns).
        /// Response Details: The sale detail of the Sales tab, or null when the member has no such receipt.
        /// </remarks>
        /// <param name="lookup">The sale identifier or the receipt number.</param>
        /// <returns>The sale, or null.</returns>
        public async Task<StoreSaleDetailResult?> GetMyReceiptAsync(StoreSaleLookupDTO lookup)
        {
            ArgumentNullException.ThrowIfNull(lookup);
            var parameters = Scope(DefaultNumber.Ten);
            parameters.Add(Params.StoreSale.SaleId, lookup.SaleId, DbType.Int64);
            parameters.Add(Params.StoreSale.ReceiptNumber, lookup.ReceiptNumber, DbType.String, size: StoreLimits.ReceiptNumberMaxLength);
            var sale = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreShopManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<StoreSaleHeaderResult>();
                return header is null ? null : new StoreSaleDetailResult
                {
                    Header = header,
                    Lines = [.. await grid.ReadAsync<StoreSaleLineResult>()],
                    Payments = [.. await grid.ReadAsync<StoreSalePaymentResult>()],
                    Returns = [.. await grid.ReadAsync<StoreSaleReturnResult>()]
                };
            }, CommandType.StoredProcedure);
            return sale;
        }

        /// <summary>
        /// Reads one page of the returns of the sales of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the My Returns tab.
        /// Request Flow: IStoreShopService.GetMyReturnsAsync() -> IStoreShopRepository.GetMyReturnsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Only the returns of sales of which the signed-in member is the buyer.
        /// Repository Interaction: Runs StoredProcedure.StoreShopManage with ActionId DefaultNumber.Eleven through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of StoreReturnBaseResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<StoreReturnBaseResult>> GetMyReturnsAsync(StoreMyReturnQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Eleven);
            StoreInventoryRepository.AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreShopManage, parameters, async grid => new PagedResult<StoreReturnBaseResult>
            {
                Items = [.. await grid.ReadAsync<StoreReturnBaseResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the delivery fee of the cart of the signed-in member for a ZIP code.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the fee and the total in the cart before the order is placed.
        /// Request Flow: IStoreShopService.GetDeliveryFeeAsync() -> IStoreShopRepository.GetDeliveryFeeAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The zone with the longest ZIP prefix that matches, its fee (0 above the free-above amount) and the totals of the cart.
        /// Repository Interaction: Runs StoredProcedure.StoreShopManage with ActionId DefaultNumber.Twelve through IDapperHandler.QuerySingleAsync.
        /// Response Details: The fee row: Result 1, or a refusal code.
        /// </remarks>
        /// <param name="query">The ZIP code.</param>
        /// <returns>The fee.</returns>
        public async Task<StoreDeliveryFeeResult> GetDeliveryFeeAsync(StoreDeliveryFeeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Twelve);
            parameters.Add(Params.StoreShop.Zip, query.Zip, DbType.String, size: StoreLimits.ZipMaxLength);
            var fee = await dapperHandler.QuerySingleAsync<StoreDeliveryFeeResult>(StoredProcedure.StoreShopManage, parameters, CommandType.StoredProcedure);
            return fee;
        }

        /// <summary>
        /// Reads the delivery zones the member can order to.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the zones, their ZIP prefixes and fees in the cart.
        /// Request Flow: IStoreShopService.GetDeliveryZonesAsync() -> IStoreShopRepository.GetDeliveryZonesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The active live zones of the parish by name, at most 50; none while delivery is not available.
        /// Repository Interaction: Runs StoredProcedure.StoreShopManage with ActionId DefaultNumber.Thirteen through IDapperHandler.QueryAsync.
        /// Response Details: The zones.
        /// </remarks>
        /// <returns>The zones.</returns>
        public async Task<List<StoreDeliveryZoneBaseResult>> GetDeliveryZonesAsync()
        {
            var zones = await dapperHandler.QueryAsync<StoreDeliveryZoneBaseResult>(StoredProcedure.StoreShopManage, Scope(DefaultNumber.Thirteen), CommandType.StoredProcedure);
            return [.. zones];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds, changes or removes one cart line of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add To Cart button and the quantity editor of the cart.
        /// Request Flow: IStoreShopService.SaveCartLineAsync() -> IStoreShopRepository.SaveCartLineAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure refuses when ordering is off, sets the quantity of the item in the cart and removes the line at 0.
        /// Repository Interaction: Runs StoredProcedure.StoreShopManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 and the number of cart lines, or a refusal code.
        /// </remarks>
        /// <param name="input">The item and the quantity.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreCartOutcomeResult> SaveCartLineAsync(StoreCartLineDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.StoreOrder.ItemId, input.ItemId, DbType.Int32);
            parameters.Add(Params.StoreOrder.Quantity, input.Quantity, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<StoreCartOutcomeResult>(StoredProcedure.StoreShopManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Empties the cart of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Clear Cart button.
        /// Request Flow: IStoreShopService.ClearCartAsync() -> IStoreShopRepository.ClearCartAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure refuses when ordering is off and deletes the cart lines of the member.
        /// Repository Interaction: Runs StoredProcedure.StoreShopManage with ActionId DefaultNumber.Four through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a refusal code.
        /// </remarks>
        /// <returns>The outcome.</returns>
        public async Task<StoreCartOutcomeResult> ClearCartAsync()
        {
            var outcome = await dapperHandler.QuerySingleAsync<StoreCartOutcomeResult>(StoredProcedure.StoreShopManage, Scope(DefaultNumber.Four), CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Places an order from the cart and reserves the stock.
        /// </summary>
        /// <remarks>
        /// Purpose: The Place Order button of the cart.
        /// Request Flow: IStoreShopService.PlaceOrderAsync() -> IStoreShopRepository.PlaceOrderAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the items, the available stock and the limits, numbers the order, saves the prices and tax, reserves the stock and clears the cart in one transaction.
        /// Repository Interaction: Runs StoredProcedure.StoreShopManage with ActionId DefaultNumber.Five through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 and the order, or a refusal code.
        /// </remarks>
        /// <param name="input">The note, the key, the fulfilment type and the delivery address.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreOrderPlaceOutcomeResult> PlaceOrderAsync(StoreOrderPlaceDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.StoreSale.Notes, input.Notes, DbType.String, size: StoreLimits.OrderNotesMaxLength);
            parameters.Add(Params.StoreSale.IdempotencyKey, input.IdempotencyKey, DbType.String, size: StoreLimits.IdempotencyKeyMaxLength);
            parameters.Add(Params.StoreShop.FulfilmentType, input.FulfilmentType, DbType.Byte);
            parameters.Add(Params.StorePayment.PaymentMode, input.PaymentMode, DbType.Byte);
            parameters.Add(Params.StoreShop.RecipientName, input.Address?.RecipientName, DbType.String, size: StoreLimits.RecipientNameMaxLength);
            parameters.Add(Params.StoreShop.Phone, input.Address?.Phone, DbType.String, size: StoreLimits.PhoneMaxLength);
            parameters.Add(Params.Common.AddressLine1, input.Address?.AddressLine1, DbType.String, size: StoreLimits.AddressLineMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.Address?.AddressLine2, DbType.String, size: StoreLimits.AddressLineMaxLength);
            parameters.Add(Params.Common.City, input.Address?.City, DbType.String, size: StoreLimits.DeliveryCityMaxLength);
            parameters.Add(Params.StoreShop.State, input.Address?.State, DbType.String, size: StoreLimits.DeliveryStateMaxLength);
            parameters.Add(Params.StoreShop.Zip, input.Address?.Zip, DbType.String, size: StoreLimits.ZipMaxLength);
            parameters.Add(Params.StoreShop.Instructions, input.Address?.Instructions, DbType.String, size: StoreLimits.DeliveryInstructionsMaxLength);
            parameters.Add(Params.StoreShop.IsGift, input.Gift is not null, DbType.Boolean);
            parameters.Add(Params.StoreShop.GiftRecipientName, input.Gift?.RecipientName, DbType.String, size: StoreLimits.GiftRecipientNameMaxLength);
            parameters.Add(Params.StoreShop.GiftRecipientEmail, input.Gift?.RecipientEmail, DbType.String, size: StoreLimits.GiftRecipientEmailMaxLength);
            parameters.Add(Params.StoreShop.GiftRecipientPhone, input.Gift?.RecipientPhone, DbType.String, size: StoreLimits.PhoneMaxLength);
            parameters.Add(Params.StoreShop.GiftMessage, input.Gift?.Message, DbType.String, size: StoreLimits.GiftMessageMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<StoreOrderPlaceOutcomeResult>(StoredProcedure.StoreShopManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Cancels an order of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel Order button of My Orders.
        /// Request Flow: IStoreShopService.CancelMyOrderAsync() -> IStoreShopRepository.CancelMyOrderAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure cancels only an own order that is New or Confirmed and releases its reservations.
        /// Repository Interaction: Runs StoredProcedure.StoreShopManage with ActionId DefaultNumber.Eight through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 when done, or a refusal code.
        /// </remarks>
        /// <param name="input">The order and the reason.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreOutcomeResult> CancelMyOrderAsync(StoreMyOrderCancelDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Eight);
            parameters.Add(Params.StoreOrder.OrderId, input.OrderId, DbType.Int64);
            parameters.Add(Params.StoreSale.Reason, input.Reason, DbType.String, size: StoreLimits.OrderReasonMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<StoreOutcomeResult>(StoredProcedure.StoreShopManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the parish and the user of the token.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            return parameters;
        }

        #endregion Helpers
    }
}
