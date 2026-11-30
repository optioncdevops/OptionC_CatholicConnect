namespace CatholicConnect.Parish.Application.Contracts.StorePayment
{
    /// <summary>
    /// Business-logic contract of the member side of the online payment of the Virtual Store (feature 124, own order only): start the payment of an order on the provider's hosted
    /// page, poll its payment status and read the signed return of the hosted page as a hint. The amount is always the stored order total; only the signed callback marks an order paid.
    /// </summary>
    public interface IStorePaymentService
    {
        #region GET Methods

        /// <summary>
        /// Returns the payment status of an order of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The poll of the return page and My Orders.
        /// Request Flow: StoreShopController.GetPaymentStatus() -> IStorePaymentService.GetPaymentStatusAsync() -> IStorePaymentRepository.GetPaymentStatusAsync().
        /// Validation Details: StoreOrderIdDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Only the member's own order; no gateway data is answered.
        /// Repository Interaction: Calls IStorePaymentRepository.GetPaymentStatusAsync().
        /// Response Details: Success with the status; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order.</param>
        /// <returns>ResultArgs containing the status.</returns>
        Task<ResultArgs> GetPaymentStatusAsync(StoreOrderIdDTO input);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Starts the online payment of an order: creates the attempt and opens the provider's hosted page.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pay Now button and the step after Place Order.
        /// Request Flow: StoreShopController.StartPayment() -> IStorePaymentService.StartPaymentAsync() -> IStorePaymentRepository.StartAttemptAsync(), IPaymentGateway.StartCheckoutAsync(), IStorePaymentRepository.RecordStartAsync().
        /// Validation Details: StorePaymentStartDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The amount is the stored order total, never a request value; the same key answers the same attempt; a provider refusal or failure records a start failure and answers 503 with a fixed message; the page address is returned once and never stored or logged.
        /// Repository Interaction: Calls IStorePaymentRepository.StartAttemptAsync() and RecordStartAsync(), and IPaymentGateway.StartCheckoutAsync().
        /// Response Details: Success with "Payment Started Successfully." and the page address; UnAuthorized; NotFound; Conflict (not awaiting payment); UnprocessableEntity (online payment off); 503 (provider); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order and the key.</param>
        /// <returns>ResultArgs containing the page address.</returns>
        Task<ResultArgs> StartPaymentAsync(StorePaymentStartDTO input);

        /// <summary>
        /// Reads the signed return of the hosted page as a hint and answers the payment status from the server.
        /// </summary>
        /// <remarks>
        /// Purpose: The return page of the member app.
        /// Request Flow: StoreShopController.ConfirmReturn() -> IStorePaymentService.ConfirmReturnAsync() -> IPaymentSignatureVerifier.VerifyReturn(), IStorePaymentRepository.GetPaymentStatusAsync().
        /// Validation Details: StorePaymentReturnDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The signature, its age (300 seconds) and the partner user (the caller) are checked; an amount in the return must equal the stored amount; nothing is stored and no order is ever marked paid here.
        /// Repository Interaction: Calls IStorePaymentRepository.GetPaymentStatusAsync().
        /// Response Details: Success with the status; BadRequest (the return is not valid); UnAuthorized; NotFound; UnprocessableEntity (amount); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The signed return.</param>
        /// <returns>ResultArgs containing the status.</returns>
        Task<ResultArgs> ConfirmReturnAsync(StorePaymentReturnDTO input);

        #endregion POST Methods
    }
}
