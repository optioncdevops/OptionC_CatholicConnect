namespace CatholicConnect.Parish.Application.Contracts.StorePayment
{
    /// <summary>
    /// Business-logic contract of sending refunds to the payment gateway (Phase D): after the commit of a cancel, a return or a callback, and again from the payment job. The gateway
    /// is never called inside a database transaction, a refund is never sent twice (the idempotency key goes with it) and a failure never undoes the cancel or the return.
    /// </summary>
    public interface IStoreRefundService
    {
        /// <summary>
        /// Sends the refunds waiting for an order or a return.
        /// </summary>
        /// <remarks>
        /// Purpose: Make the refund the cancel, the return or the callback created.
        /// Request Flow: StoreOrderService, StoreShopService, StoreReturnService, StorePaymentCallbackService -> IStoreRefundService.SendRefundsAsync() -> IStorePaymentRepository.GetPendingRefundsAsync(), SendRefundAsync().
        /// Validation Details: None.
        /// Business Logic: Reads the Requested and Sent refunds of the lookup and sends each one; it never throws, so the caller's answer never changes.
        /// Repository Interaction: Calls IStorePaymentRepository.GetPendingRefundsAsync().
        /// Response Details: Success with the number of refunds handled; InternalServerError (logged).
        /// </remarks>
        /// <param name="lookup">The order or the return and the optional parish.</param>
        /// <returns>ResultArgs with the number of refunds handled.</returns>
        Task<ResultArgs> SendRefundsAsync(StorePaymentRefundLookupDTO lookup);

        /// <summary>
        /// Sends one refund to the gateway and records the result.
        /// </summary>
        /// <remarks>
        /// Purpose: One refund call.
        /// Request Flow: IStoreRefundService.SendRefundsAsync(), StorePaymentJobService, StorePaymentOfficeService.RetryRefundAsync() -> IStoreRefundService.SendRefundAsync() -> IPaymentGateway.RefundAsync(), IStorePaymentRepository.RecordRefundAsync().
        /// Validation Details: None.
        /// Business Logic: Done records Done with the provider reference; a decline records Failed (it becomes Manual Pending); no answer (provider unavailable) records Sent, which the procedure retries with a back-off and ends in Manual Pending; a gateway without a refund call, or a payment without a reference, records Manual Pending. The gateway reference and key are never logged.
        /// Repository Interaction: Calls IPaymentGateway.RefundAsync() and IStorePaymentRepository.RecordRefundAsync().
        /// Response Details: Success when done; UnprocessableEntity when declined or made by hand; 503 when the provider is unavailable; InternalServerError (logged); the ResultData is the PaymentRefundOutcome.
        /// </remarks>
        /// <param name="refund">The refund due.</param>
        /// <returns>ResultArgs with the outcome of the gateway call.</returns>
        Task<ResultArgs> SendRefundAsync(StorePaymentRefundDueResult refund);
    }
}
