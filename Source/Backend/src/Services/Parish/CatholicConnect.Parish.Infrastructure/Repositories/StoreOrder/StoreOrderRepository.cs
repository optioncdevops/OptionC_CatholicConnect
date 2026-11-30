namespace CatholicConnect.Parish.Infrastructure.Repositories.StoreOrder
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IStoreOrderRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_StoreOrder_Manage through IDapperHandler with the parish and the user of UserContextData (the procedure scopes every row to the parish); the expiry job
    ///   calls it with no parish and no user; only Result DTOs leave this layer.
    /// </summary>
    public class StoreOrderRepository(IDapperHandler dapperHandler, UserContextData userContext): IStoreOrderRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the order queue.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Orders tab and its export.
        /// Request Flow: IStoreOrderService.GetOrdersAsync() -> IStoreOrderRepository.GetOrdersAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The orders of the parish filtered, searched, sorted and paged in SQL; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.StoreOrderManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of StoreOrderRowResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<StoreOrderRowResult>> GetOrdersAsync(StoreOrderQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.One);
            parameters.Add(Params.StoreOrder.OrderStatus, query.OrderStatus, DbType.Byte);
            parameters.Add(Params.StoreSale.DateFrom, query.DateFrom, DbType.Date);
            parameters.Add(Params.StoreSale.DateTo, query.DateTo, DbType.Date);
            parameters.Add(Params.StoreSale.MemberId, query.MemberId, DbType.Int32);
            parameters.Add(Params.StoreOrder.ExpiringHours, query.ExpiringHours, DbType.Int32);
            StoreInventoryRepository.AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreOrderManage, parameters, async grid => new PagedResult<StoreOrderRowResult>
            {
                Items = [.. await grid.ReadAsync<StoreOrderRowResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one order with its member, lines and status history.
        /// </summary>
        /// <remarks>
        /// Purpose: The order details of the Orders tab.
        /// Request Flow: IStoreOrderService.GetOrderAsync() -> IStoreOrderRepository.GetOrderAsync() -> SQL Server.
        /// Validation Details: None; the identifier DTO was validated before the action ran.
        /// Business Logic: The order of the parish only.
        /// Repository Interaction: Runs StoredProcedure.StoreOrderManage with ActionId DefaultNumber.Two through IDapperHandler.QueryMultipleAsync (the header, the lines, the history, the reservations).
        /// Response Details: The detail, or null when the parish has no such order.
        /// </remarks>
        /// <param name="input">The order identifier.</param>
        /// <returns>The order, or null.</returns>
        public async Task<StoreOrderDetailResult?> GetOrderAsync(StoreOrderIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.StoreOrder.OrderId, input.OrderId, DbType.Int64);
            var order = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreOrderManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<StoreOrderOfficeHeaderResult>();
                return header is null ? null : new StoreOrderDetailResult
                {
                    Header = header,
                    Lines = [.. await grid.ReadAsync<StoreOrderLineResult>()],
                    History = [.. await grid.ReadAsync<StoreOrderOfficeHistoryResult>()],
                    Reservations = [.. await grid.ReadAsync<StoreOrderReservationResult>()]
                };
            }, CommandType.StoredProcedure);
            return order;
        }

        /// <summary>
        /// Reads the cards of the order queue.
        /// </summary>
        /// <remarks>
        /// Purpose: The cards of the Orders tab.
        /// Request Flow: IStoreOrderService.GetOrderSummaryAsync() -> IStoreOrderRepository.GetSummaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Counts the orders of the parish by status and the open orders that expire within 24 hours.
        /// Repository Interaction: Runs StoredProcedure.StoreOrderManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: The counts.
        /// </remarks>
        /// <returns>The counts.</returns>
        public async Task<StoreOrderSummaryResult> GetSummaryAsync()
        {
            var summary = await dapperHandler.QuerySingleAsync<StoreOrderSummaryResult>(StoredProcedure.StoreOrderManage, Scope(DefaultNumber.Three), CommandType.StoredProcedure);
            return summary;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Moves an order to Confirmed, Packed or Ready For Pickup.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirm, Mark Packed and Mark Ready buttons of the order.
        /// Request Flow: IStoreOrderService.ChangeOrderStatusAsync() -> IStoreOrderRepository.ChangeStatusAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure moves the order forward only and writes the status history; the outcome names the member so the service can tell the member.
        /// Repository Interaction: Runs StoredProcedure.StoreOrderManage with ActionId DefaultNumber.Four through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 when done, or a refusal code.
        /// </remarks>
        /// <param name="input">The order, the new status and the note.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreOrderChangeOutcomeResult> ChangeStatusAsync(StoreOrderStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.StoreOrder.OrderId, input.OrderId, DbType.Int64);
            parameters.Add(Params.StoreOrder.ToStatus, input.ToStatus, DbType.Byte);
            parameters.Add(Params.StoreOrder.Note, input.Note, DbType.String, size: StoreLimits.OrderReasonMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<StoreOrderChangeOutcomeResult>(StoredProcedure.StoreOrderManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Completes an order at pickup.
        /// </summary>
        /// <remarks>
        /// Purpose: The Complete Order form of the order.
        /// Request Flow: IStoreOrderService.CompleteOrderAsync() -> IStoreOrderRepository.CompleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the payments, creates the sale with the saved prices, posts the Sale movements, fulfils the reservations and closes the order in one transaction.
        /// Repository Interaction: Runs StoredProcedure.StoreOrderManage with ActionId DefaultNumber.Five through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 and the sale, or a refusal code.
        /// </remarks>
        /// <param name="input">The order, the payments, the note and the key.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreOrderCompleteOutcomeResult> CompleteAsync(StoreOrderCompleteDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var payments = StoreSaleRepository.ToPaymentTable(input.Payments);
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.StoreOrder.OrderId, input.OrderId, DbType.Int64);
            parameters.Add(Params.StoreOrder.Note, input.Notes, DbType.String, size: StoreLimits.OrderReasonMaxLength);
            parameters.Add(Params.StoreSale.IdempotencyKey, input.IdempotencyKey, DbType.String, size: StoreLimits.IdempotencyKeyMaxLength);
            parameters.Add(Params.StoreSale.Payments, payments.AsTableValuedParameter(StoredProcedure.StoreSalePaymentType));
            var outcome = await dapperHandler.QuerySingleAsync<StoreOrderCompleteOutcomeResult>(StoredProcedure.StoreOrderManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Cancels an order of the queue.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel Order button of the order.
        /// Request Flow: IStoreOrderService.CancelOrderAsync() -> IStoreOrderRepository.CancelAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure cancels any order before Completed and releases its reservations; the outcome names the member so the service can tell the member.
        /// Repository Interaction: Runs StoredProcedure.StoreOrderManage with ActionId DefaultNumber.Six through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 when done, or a refusal code.
        /// </remarks>
        /// <param name="input">The order and the reason.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreOrderChangeOutcomeResult> CancelAsync(StoreOrderCancelDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Six);
            parameters.Add(Params.StoreOrder.OrderId, input.OrderId, DbType.Int64);
            parameters.Add(Params.StoreSale.Reason, input.Reason, DbType.String, size: StoreLimits.OrderReasonMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<StoreOrderChangeOutcomeResult>(StoredProcedure.StoreOrderManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Extends the hold of an open order.
        /// </summary>
        /// <remarks>
        /// Purpose: The Extend Hold button of the order.
        /// Request Flow: IStoreOrderService.ExtendOrderAsync() -> IStoreOrderRepository.ExtendAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure adds the hours to the end of the hold of an open order and to its reservations.
        /// Repository Interaction: Runs StoredProcedure.StoreOrderManage with ActionId DefaultNumber.Seven through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 and the new end of the hold, or a refusal code.
        /// </remarks>
        /// <param name="input">The order and the hours.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreOrderExtendOutcomeResult> ExtendAsync(StoreOrderExtendDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Seven);
            parameters.Add(Params.StoreOrder.OrderId, input.OrderId, DbType.Int64);
            parameters.Add(Params.StoreOrder.Hours, input.Hours, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<StoreOrderExtendOutcomeResult>(StoredProcedure.StoreOrderManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Closes the open orders whose hold has ended (the expiry job).
        /// </summary>
        /// <remarks>
        /// Purpose: Release the stock of the orders nobody collected.
        /// Request Flow: StoreReservationExpiryWorker -> IStoreOrderService.ExpireOrdersAsync() -> IStoreOrderRepository.ExpireAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Cancels, with the source Expired, the open orders of every parish whose hold has ended, at most the batch size in one call, releases their reservations; the answer names the members so the service can tell them.
        /// Repository Interaction: Runs StoredProcedure.StoreOrderManage with ActionId DefaultNumber.Ten through IDapperHandler.QueryMultipleAsync (the count, the orders); no parish and no user are passed.
        /// Response Details: The number of orders expired and the orders.
        /// </remarks>
        /// <param name="batch">The most orders to close in this call.</param>
        /// <returns>The orders expired.</returns>
        public async Task<StoreOrderExpireResult> ExpireAsync(int batch)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Ten, DbType.Int32);
            parameters.Add(Params.Common.ParishId, null, DbType.Int32);
            parameters.Add(Params.StoreOrder.Batch, batch, DbType.Int32);
            var expired = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreOrderManage, parameters, async grid => new StoreOrderExpireResult
            {
                Expired = await grid.ReadSingleAsync<int>(),
                Orders = [.. await grid.ReadAsync<StoreExpiredOrderResult>()]
            }, CommandType.StoredProcedure);
            return expired;
        }

        /// <summary>
        /// Writes notifications to the members about their orders.
        /// </summary>
        /// <remarks>
        /// Purpose: Tell a member that an order was confirmed, is ready for pickup, was cancelled by the parish office or expired.
        /// Request Flow: IStoreOrderService.ChangeOrderStatusAsync(), CancelOrderAsync() and ExpireOrdersAsync() -> IStoreOrderRepository.NotifyAsync() -> SQL Server.
        /// Validation Details: None; the service builds the notifications.
        /// Business Logic: Inserts all the notifications into the feed of the members (Parish.Notification) in one statement; a notification with no recipient is left out.
        /// Repository Interaction: Runs QueryText.StoreOrderNotificationInsert through IDapperHandler.ExecuteAsync with the notifications as one JSON text.
        /// Response Details: The number of rows written.
        /// </remarks>
        /// <param name="notifications">The notifications.</param>
        /// <returns>The number of notifications written.</returns>
        public async Task<int> NotifyAsync(IReadOnlyList<StoreOrderNotificationDTO> notifications)
        {
            ArgumentNullException.ThrowIfNull(notifications);
            var parameters = new DynamicParameters();
            parameters.Add(Params.StoreOrder.Notifications, CommonMethods.SerializeObject(notifications), DbType.String);
            int written = notifications.Count == 0 ? 0 : await dapperHandler.ExecuteAsync(QueryText.StoreOrderNotificationInsert, parameters);
            return written;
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
