namespace CatholicConnect.Parish.Application.Contracts.StorePayment
{
    /// <summary>
    /// Business-logic contract of the anonymous provider callback of the online payment: the signature check over the raw body and the application of a verified event. The signature
    /// is the only control of the endpoint, so nothing is applied before it holds.
    /// </summary>
    public interface IStorePaymentCallbackService
    {
        /// <summary>
        /// Checks the signature of a callback over its raw body.
        /// </summary>
        /// <remarks>
        /// Purpose: Accept only callbacks signed by the provider, before the body is bound.
        /// Request Flow: StorePaymentSignatureFilter -> IStorePaymentCallbackService.CheckSignature() -> IPaymentSignatureVerifier.VerifyCallback().
        /// Validation Details: None.
        /// Business Logic: HMAC-SHA256 of the raw body with the callback secret, compared in fixed time; neither the body nor the signature is logged.
        /// Repository Interaction: None.
        /// Response Details: Success, or Unauthorized with "The Signature Is Not Valid.".
        /// </remarks>
        /// <param name="signature">The X-Payment-Signature header, or null.</param>
        /// <param name="body">The raw body.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        ResultArgs CheckSignature(string? signature, string body);

        /// <summary>
        /// Applies a verified callback.
        /// </summary>
        /// <remarks>
        /// Purpose: The authoritative confirmation of a payment.
        /// Request Flow: StorePaymentCallbackController.Callback() -> IStorePaymentCallbackService.ApplyCallbackAsync() -> IStorePaymentRepository.ApplyEventAsync().
        /// Validation Details: StorePaymentCallbackDTOValidator ran before the action; the signature was checked before the body was bound.
        /// Business Logic: The SQL procedure is idempotent by reference, status and body hash and checks the amount against the stored one; a repeat answers 200 and applies nothing; an unknown payment answers 404; a refusal answers a fixed text; a paid order tells the member; a double or late payment creates a refund that is sent at once.
        /// Repository Interaction: Calls IStorePaymentRepository.ApplyEventAsync(), IStoreOrderRepository.NotifyAsync() and IStoreRefundService.SendRefundsAsync().
        /// Response Details: Success for an applied, repeated or ignored event; NotFound; Conflict; UnprocessableEntity; BadRequest; InternalServerError (logged, so the provider tries again).
        /// </remarks>
        /// <param name="input">The callback body.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ApplyCallbackAsync(StorePaymentCallbackDTO input);
    }
}
