namespace CatholicConnect.Parish.Infrastructure.Interfaces.StoreOrder
{
    /// <summary>
    /// Data-access contract of the order queue of the Virtual Store (feature 123) for the Parish microservice: the orders list, one order, the cards, the status steps, the
    /// completion at pickup, the cancellation, the extension of a hold and the expiry job.
    /// </summary>
    public interface IStoreOrderRepository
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
        /// Repository Interaction: Runs StoredProcedure.StoreOrderManage with ActionId DefaultNumber.One.
        /// Response Details: A PagedResult of StoreOrderRowResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<StoreOrderRowResult>> GetOrdersAsync(StoreOrderQueryDTO query);

        /// <summary>
        /// Reads one order with its member, lines and status history.
        /// </summary>
        /// <remarks>
        /// Purpose: The order details of the Orders tab.
        /// Request Flow: IStoreOrderService.GetOrderAsync() -> IStoreOrderRepository.GetOrderAsync() -> SQL Server.
        /// Validation Details: None; the identifier DTO was validated before the action ran.
        /// Business Logic: The order of the parish only.
        /// Repository Interaction: Runs StoredProcedure.StoreOrderManage with ActionId DefaultNumber.Two.
        /// Response Details: The detail, or null when the parish has no such order.
        /// </remarks>
        /// <param name="input">The order identifier.</param>
        /// <returns>The order, or null.</returns>
        Task<StoreOrderDetailResult?> GetOrderAsync(StoreOrderIdDTO input);

        /// <summary>
        /// Reads the cards of the order queue.
        /// </summary>
        /// <remarks>
        /// Purpose: The cards of the Orders tab.
        /// Request Flow: IStoreOrderService.GetOrderSummaryAsync() -> IStoreOrderRepository.GetSummaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Counts the orders of the parish by status and the open orders that expire within 24 hours.
        /// Repository Interaction: Runs StoredProcedure.StoreOrderManage with ActionId DefaultNumber.Three.
        /// Response Details: The counts.
        /// </remarks>
        /// <returns>The counts.</returns>
        Task<StoreOrderSummaryResult> GetSummaryAsync();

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
        /// Repository Interaction: Runs StoredProcedure.StoreOrderManage with ActionId DefaultNumber.Four.
        /// Response Details: The outcome row: 1 when done, or a refusal code.
        /// </remarks>
        /// <param name="input">The order, the new status and the note.</param>
        /// <returns>The outcome.</returns>
        Task<StoreOrderChangeOutcomeResult> ChangeStatusAsync(StoreOrderStatusDTO input);

        /// <summary>
        /// Completes an order at pickup.
        /// </summary>
        /// <remarks>
        /// Purpose: The Complete Order form of the order.
        /// Request Flow: IStoreOrderService.CompleteOrderAsync() -> IStoreOrderRepository.CompleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the payments, creates the sale with the saved prices, posts the Sale movements, fulfils the reservations and closes the order in one transaction.
        /// Repository Interaction: Runs StoredProcedure.StoreOrderManage with ActionId DefaultNumber.Five.
        /// Response Details: The outcome row: 1 and the sale, or a refusal code.
        /// </remarks>
        /// <param name="input">The order, the payments, the note and the key.</param>
        /// <returns>The outcome.</returns>
        Task<StoreOrderCompleteOutcomeResult> CompleteAsync(StoreOrderCompleteDTO input);

        /// <summary>
        /// Cancels an order of the queue.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel Order button of the order.
        /// Request Flow: IStoreOrderService.CancelOrderAsync() -> IStoreOrderRepository.CancelAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure cancels any order before Completed and releases its reservations; the outcome names the member so the service can tell the member.
        /// Repository Interaction: Runs StoredProcedure.StoreOrderManage with ActionId DefaultNumber.Six.
        /// Response Details: The outcome row: 1 when done, or a refusal code.
        /// </remarks>
        /// <param name="input">The order and the reason.</param>
        /// <returns>The outcome.</returns>
        Task<StoreOrderChangeOutcomeResult> CancelAsync(StoreOrderCancelDTO input);

        /// <summary>
        /// Extends the hold of an open order.
        /// </summary>
        /// <remarks>
        /// Purpose: The Extend Hold button of the order.
        /// Request Flow: IStoreOrderService.ExtendOrderAsync() -> IStoreOrderRepository.ExtendAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure adds the hours to the end of the hold of an open order and to its reservations.
        /// Repository Interaction: Runs StoredProcedure.StoreOrderManage with ActionId DefaultNumber.Seven.
        /// Response Details: The outcome row: 1 and the new end of the hold, or a refusal code.
        /// </remarks>
        /// <param name="input">The order and the hours.</param>
        /// <returns>The outcome.</returns>
        Task<StoreOrderExtendOutcomeResult> ExtendAsync(StoreOrderExtendDTO input);

        /// <summary>
        /// Closes the open orders whose hold has ended (the expiry job).
        /// </summary>
        /// <remarks>
        /// Purpose: Release the stock of the orders nobody collected.
        /// Request Flow: StoreReservationExpiryWorker -> IStoreOrderService.ExpireOrdersAsync() -> IStoreOrderRepository.ExpireAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Cancels, with the source Expired, the open orders of every parish whose hold has ended, at most the batch size in one call, releases their reservations; the answer names the members so the service can tell them.
        /// Repository Interaction: Runs StoredProcedure.StoreOrderManage with ActionId DefaultNumber.Ten (no parish and no user: the job is not a request).
        /// Response Details: The number of orders expired and the orders.
        /// </remarks>
        /// <param name="batch">The most orders to close in this call.</param>
        /// <returns>The orders expired.</returns>
        Task<StoreOrderExpireResult> ExpireAsync(int batch);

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
        Task<int> NotifyAsync(IReadOnlyList<StoreOrderNotificationDTO> notifications);

        #endregion POST Methods
    }
}
