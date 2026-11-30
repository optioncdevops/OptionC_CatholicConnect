namespace CatholicConnect.Parish.Application.Contracts.StoreOrder
{
    /// <summary>
    /// Business-logic contract of the order queue of the Virtual Store (feature 123) for the Parish microservice: the orders list and its export, one order, the cards, the status
    /// steps, the completion at pickup, the cancellation, the extension of a hold and the expiry job.
    /// </summary>
    public interface IStoreOrderService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the order queue.
        /// </summary>
        /// <remarks>
        /// Purpose: The Orders tab.
        /// Request Flow: StoreOrderController.GetOrders() -> IStoreOrderService.GetOrdersAsync() -> IStoreOrderRepository.GetOrdersAsync().
        /// Validation Details: StoreOrderQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IStoreOrderRepository.GetOrdersAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetOrdersAsync(StoreOrderQueryDTO query);

        /// <summary>
        /// Returns one order with its member, lines, status history and reservations.
        /// </summary>
        /// <remarks>
        /// Purpose: The order details of the Orders tab.
        /// Request Flow: StoreOrderController.GetOrder() -> IStoreOrderService.GetOrderAsync() -> IStoreOrderRepository.GetOrderAsync().
        /// Validation Details: StoreOrderIdDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The order of the signed-in parish only; another parish's order is not found.
        /// Repository Interaction: Calls IStoreOrderRepository.GetOrderAsync().
        /// Response Details: Success with the order; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order identifier.</param>
        /// <returns>ResultArgs containing the order.</returns>
        Task<ResultArgs> GetOrderAsync(StoreOrderIdDTO input);

        /// <summary>
        /// Returns the cards of the order queue.
        /// </summary>
        /// <remarks>
        /// Purpose: The cards of the Orders tab.
        /// Request Flow: StoreOrderController.GetOrderSummary() -> IStoreOrderService.GetOrderSummaryAsync() -> IStoreOrderRepository.GetSummaryAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IStoreOrderRepository.GetSummaryAsync().
        /// Response Details: Success with the counts; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the counts.</returns>
        Task<ResultArgs> GetOrderSummaryAsync();

        /// <summary>
        /// Returns the order queue as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Orders tab.
        /// Request Flow: StoreOrderController.ExportOrders() -> IStoreOrderService.ExportOrdersAsync() -> IStoreOrderRepository.GetOrdersAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StoreOrderQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax rows (the paging of the request is ignored); more matching rows are refused; the sheet holds the letterhead, the title, the filters, the typed rows and the "Printed On ... By ..." line.
        /// Repository Interaction: Calls IStoreOrderRepository.GetOrdersAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> ExportOrdersAsync(StoreOrderQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Moves an order to Confirmed, Packed or Ready For Pickup.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirm, Mark Packed and Mark Ready buttons of the order.
        /// Request Flow: StoreOrderController.ChangeOrderStatus() -> IStoreOrderService.ChangeOrderStatusAsync() -> IStoreOrderRepository.ChangeStatusAsync().
        /// Validation Details: StoreOrderStatusDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure moves the order forward only and answers a refusal when the order is closed or the move goes backwards; maps the outcome to a catalog message; when the order is Confirmed or Ready For Pickup the member gets a notification (a failure to write it is logged and never changes the answer).
        /// Repository Interaction: Calls IStoreOrderRepository.ChangeStatusAsync().
        /// Response Details: Success with "Order Status Updated Successfully."; UnAuthorized; NotFound; Conflict (the move is not valid or the order is closed); UnprocessableEntity (a value out of range); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order, the new status and the note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ChangeOrderStatusAsync(StoreOrderStatusDTO input);

        /// <summary>
        /// Completes an order at pickup.
        /// </summary>
        /// <remarks>
        /// Purpose: The Complete Order form of the order.
        /// Request Flow: StoreOrderController.CompleteOrder() -> IStoreOrderService.CompleteOrderAsync() -> IStoreOrderRepository.CompleteAsync().
        /// Validation Details: StoreOrderCompleteDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure checks the payments, creates the sale with the saved prices, posts the Sale movements and closes the order in one transaction; a refusal about one item keeps the outcome as data so the screen can mark it.
        /// Repository Interaction: Calls IStoreOrderRepository.CompleteAsync().
        /// Response Details: Created with "Order Completed Successfully." and the receipt; UnAuthorized; NotFound; Conflict (key reused, status or order closed); UnprocessableEntity (payment or stock); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order, the payments, the note and the key.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> CompleteOrderAsync(StoreOrderCompleteDTO input);

        /// <summary>
        /// Cancels an order of the queue.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel Order button of the order.
        /// Request Flow: StoreOrderController.CancelOrder() -> IStoreOrderService.CancelOrderAsync() -> IStoreOrderRepository.CancelAsync().
        /// Validation Details: StoreOrderCancelDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure cancels any order before Completed and releases its reservations; the member gets a notification with the reason (a failure to write it is logged and never changes the answer).
        /// Repository Interaction: Calls IStoreOrderRepository.CancelAsync().
        /// Response Details: Success with "Order Cancelled Successfully."; UnAuthorized; NotFound; Conflict (the order is already closed); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> CancelOrderAsync(StoreOrderCancelDTO input);

        /// <summary>
        /// Extends the hold of an open order.
        /// </summary>
        /// <remarks>
        /// Purpose: The Extend Hold button of the order.
        /// Request Flow: StoreOrderController.ExtendOrder() -> IStoreOrderService.ExtendOrderAsync() -> IStoreOrderRepository.ExtendAsync().
        /// Validation Details: StoreOrderExtendDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure adds the hours to the end of the hold of an open order.
        /// Repository Interaction: Calls IStoreOrderRepository.ExtendAsync().
        /// Response Details: Success with "Hold Extended Successfully." and the new end of the hold; UnAuthorized; NotFound; Conflict (the order is closed); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order and the hours.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ExtendOrderAsync(StoreOrderExtendDTO input);

        /// <summary>
        /// Closes the open orders whose hold has ended (the expiry job).
        /// </summary>
        /// <remarks>
        /// Purpose: Release the stock of the orders nobody collected.
        /// Request Flow: StoreReservationExpiryWorker -> IStoreOrderService.ExpireOrdersAsync() -> IStoreOrderRepository.ExpireAsync().
        /// Validation Details: None; the job is not a request and carries no user.
        /// Business Logic: Asks the procedure to expire at most the batch of orders of every parish, logs how many were closed and tells each member whose order expired (a failure to write the notifications is logged and never stops the job).
        /// Repository Interaction: Calls IStoreOrderRepository.ExpireAsync().
        /// Response Details: Success with a StoreOrderExpireResult; InternalServerError (logged); the job never throws.
        /// </remarks>
        /// <param name="batch">The most orders to close in this call.</param>
        /// <returns>ResultArgs containing the orders expired.</returns>
        Task<ResultArgs> ExpireOrdersAsync(int batch);

        #endregion POST Methods
    }
}
