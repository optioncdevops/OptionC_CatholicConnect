namespace CatholicConnect.Parish.Application.Contracts.StorePayment
{
    /// <summary>
    /// The anonymous MattMoney webhook of the Virtual Store: the final word on a bank debit, a void, a refund, a return or a dispute.
    /// </summary>
    public interface IStorePaymentWebhookService
    {
        /// <summary>
        /// Applies a webhook of MattMoney.
        /// </summary>
        /// <remarks>
        /// Purpose: Settle a bank debit (and follow a void, a refund, a return or a dispute) of an online order payment.
        /// Request Flow: StorePaymentWebhookController.Webhook() -> IStorePaymentWebhookService.ApplyWebhookAsync() -> IStorePaymentRepository.FindByReferenceAsync(), GetProviderKeysAsync(), IStorePaymentCallbackService.ApplyCallbackAsync().
        /// Validation Details: The path key is compared in fixed time; the body is read as a flat set of fields.
        /// Business Logic: A wrong or missing path key answers 404; the attempt is found by TransRefID and must belong to the parish whose Organization Key the webhook carries in Custom1; the transaction type and the ACH status are mapped to a gateway status and applied once through the callback service (idempotent, amount checked); an unknown reference answers 503 so MattMoney tries again; a status the store does not act on answers 200.
        /// Repository Interaction: Calls IStorePaymentRepository.FindByReferenceAsync() and GetProviderKeysAsync(), and IStorePaymentCallbackService.ApplyCallbackAsync().
        /// Response Details: Success; NotFound; Forbidden; UnprocessableEntity (no reference); 503 (not known yet, or a failure, logged).
        /// </remarks>
        /// <param name="pathKey">The key of the webhook URL.</param>
        /// <param name="body">The webhook body.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ApplyWebhookAsync(string? pathKey, JsonElement body);
    }
}
