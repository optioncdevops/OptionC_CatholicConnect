namespace CatholicConnect.Donor.Application.Contracts.Payment
{
    /// <summary>
    /// Service contract of the payments after the sale (contract v3 sections 3 and 4): the void and the full refund of a Donor Admin, and the
    /// status updates MattMoney forwards to the webhook.
    /// </summary>
    public interface IPaymentService
    {
        #region GET Methods

        /// <summary>
        /// Tells the Admin whether a donation of the organisation can be voided or refunded.
        /// </summary>
        /// <remarks>
        /// Purpose: The Void / Refund action of the Admin donation history (a cash or cheque donation has none).
        /// Request Flow: PaymentController.GetReversal() -> IPaymentService.GetReversalAsync() -> IPaymentRepository.
        /// Validation Details: PaymentReversalKeyDTOValidator ran before the action.
        /// Business Logic: Never the token or MattMoney's references.
        /// Repository Interaction: IPaymentRepository.GetReversalSourceAsync().
        /// Response Details: ResultArgs with the PaymentReversalStateResult.
        /// </remarks>
        /// <param name="key">The donation.</param>
        /// <returns>ResultArgs with the state.</returns>
        Task<ResultArgs> GetReversalAsync(PaymentReversalKeyDTO key);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Voids or refunds, in full, a donation of the signed-in Admin's organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Void (before settlement) and Refund (after settlement) on the Admin donation list.
        /// Request Flow: PaymentController.Void() / Refund() -> IPaymentService.ReverseAsync() -> IPaymentRepository, IPaymentGateway.
        /// Validation Details: PaymentReversalKeyDTOValidator ran before the action.
        /// Business Logic: The donation must be of the Admin's organisation, paid through a saved method, not reversed yet and in a status that allows it.
        /// Repository Interaction: IPaymentRepository.GetReversalSourceAsync(), RecordReversalAsync().
        /// Response Details: ResultArgs with the PaymentReversalResult.
        /// </remarks>
        /// <param name="key">The donation.</param>
        /// <param name="kind">PaymentLimits.ReversalVoid or PaymentLimits.ReversalRefund.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ReverseAsync(PaymentReversalKeyDTO key, int kind);

        /// <summary>
        /// Applies one status update MattMoney forwarded to the webhook.
        /// </summary>
        /// <remarks>
        /// Purpose: Settlement, returns, reversals, disputes, voids and refunds of Donor's payments.
        /// Request Flow: PaymentController.Webhook() -> IPaymentService.ApplyWebhookAsync() -> IPaymentRepository, IPaymentProviderRepository.
        /// Validation Details: The path key and the organisation's OrgKey (Custom1) are checked here: MattMoney does not sign its webhooks.
        /// Business Logic: Mapped to the legacy status scale and applied once per reference and status.
        /// Repository Interaction: IPaymentRepository.FindByReferenceAsync(), ApplyWebhookAsync(); IPaymentProviderRepository.GetOrganizationKeyAsync().
        /// Response Details: ResultArgs: 200 stored, 404 wrong path, 403 wrong key, 503 to be sent again.
        /// </remarks>
        /// <param name="pathKey">The secret key of the webhook URL (query string key).</param>
        /// <param name="body">The update as MattMoney forwarded it (Payroc's field names).</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ApplyWebhookAsync(string? pathKey, JsonElement body);

        #endregion POST Methods
    }
}
