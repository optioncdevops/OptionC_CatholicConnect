namespace CatholicConnect.Donor.Infrastructure.Interfaces.Payment
{
    /// <summary>
    /// Repository contract of the payments of online donations (Donor.usp_Payment_Manage and Donor.usp_PaymentRefund_Manage, scripts 019, 065):
    /// gateway results, webhook updates, the claim of the daily job, the routing of a MattMoney reference and the voids and refunds of an Admin.
    /// </summary>
    public interface IPaymentRepository
    {
        #region GET Methods

        /// <summary>
        /// Finds the payment a MattMoney reference belongs to.
        /// </summary>
        /// <remarks>
        /// Purpose: Route a webhook update to its donation and organisation before its OrgKey is checked.
        /// Request Flow: PaymentService.ApplyWebhookAsync() -> IPaymentRepository.FindByReferenceAsync() -> Donor.usp_Payment_Manage.
        /// Repository Interaction: Donor.usp_Payment_Manage ActionId 4.
        /// Response Details: The donation, its organisation and the kind of the reference, or null when unknown.
        /// </remarks>
        /// <param name="reference">MattMoney's transRefID as text.</param>
        /// <returns>The payment, or null.</returns>
        Task<PaymentReferenceResult?> FindByReferenceAsync(string reference);

        /// <summary>
        /// Reads a donation of the signed-in Admin's organisation for a void or refund.
        /// </summary>
        /// <remarks>
        /// Purpose: The amount, the status, MattMoney's references and the stored method of the donation to cancel or refund.
        /// Request Flow: PaymentService.ReverseAsync() -> IPaymentRepository.GetReversalSourceAsync() -> Donor.usp_PaymentRefund_Manage.
        /// Repository Interaction: Donor.usp_PaymentRefund_Manage ActionId 1 with UserContextData.OrganizationId.
        /// Response Details: The donation, or null when it is not of the organisation or was not paid through a saved method.
        /// </remarks>
        /// <param name="key">The donation.</param>
        /// <returns>The donation, or null.</returns>
        Task<PaymentReversalSourceResult?> GetReversalSourceAsync(PaymentReversalKeyDTO key);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Applies a gateway result to one donation (forward transitions only).
        /// </summary>
        /// <remarks>
        /// Purpose: Record MattMoney's answer to a sale of a donation the API has just saved.
        /// Request Flow: GivingService / WishlistService / RecurringChargeService -> IPaymentRepository.ApplyResultAsync() -> Donor.usp_Payment_Manage.
        /// Repository Interaction: Donor.usp_Payment_Manage ActionId 1.
        /// Response Details: The outcome (Outcome, DonationId, PaymentStatusId, ProviderReference).
        /// </remarks>
        /// <param name="input">The donation and the gateway result.</param>
        /// <returns>The outcome.</returns>
        Task<PaymentApplyResult> ApplyResultAsync(PaymentApplyDTO input);

        /// <summary>
        /// Applies a webhook update once (idempotent per reference and status).
        /// </summary>
        /// <remarks>
        /// Purpose: The status updates MattMoney forwards (settlement, return, reversal, dispute, void, refund).
        /// Request Flow: PaymentService.ApplyWebhookAsync() -> IPaymentRepository.ApplyWebhookAsync() -> Donor.usp_Payment_Manage.
        /// Repository Interaction: Donor.usp_Payment_Manage ActionId 2.
        /// Response Details: The outcome (Outcome, DonationId, PaymentStatusId, ProviderReference).
        /// </remarks>
        /// <param name="input">The reference, the new status and the reason.</param>
        /// <returns>The outcome.</returns>
        Task<PaymentApplyResult> ApplyWebhookAsync(PaymentStatusDTO input);

        /// <summary>
        /// Claims the due automatic instalments of one run of the daily job.
        /// </summary>
        /// <remarks>
        /// Purpose: Donor owns the recurring schedule and charges each instalment to the donor's Primary method.
        /// Request Flow: RecurringChargeService -> IPaymentRepository.ClaimDueInstalmentsAsync() -> Donor.usp_Payment_Manage.
        /// Repository Interaction: Donor.usp_Payment_Manage ActionId 3.
        /// Response Details: The claimed instalments, oldest first.
        /// </remarks>
        /// <param name="query">The day, the oldest date and the batch size.</param>
        /// <returns>The claimed instalments.</returns>
        Task<List<DueInstalmentResult>> ClaimDueInstalmentsAsync(RecurringChargeQueryDTO query);

        /// <summary>
        /// Claims a donation of the signed-in Admin's organisation for one void or refund, before MattMoney is called.
        /// </summary>
        /// <remarks>
        /// Purpose: Only one void or refund of a donation may reach MattMoney (a double click, two tabs or two Admins get one claim).
        /// Request Flow: PaymentService.ReverseAsync() -> IPaymentRepository.ClaimReversalAsync() -> Donor.usp_PaymentRefund_Manage.
        /// Repository Interaction: Donor.usp_PaymentRefund_Manage ActionId 3 with UserContextData.OrganizationId and UserId.
        /// Response Details: Outcome 1 claimed (RefundId), 2 not found, 3 status not allowed, 4 already reversed or in progress.
        /// </remarks>
        /// <param name="input">The donation and the kind.</param>
        /// <returns>The outcome.</returns>
        Task<PaymentReversalResult> ClaimReversalAsync(PaymentReversalClaimDTO input);

        /// <summary>
        /// Completes a claimed void or refund attempt with MattMoney's answer.
        /// </summary>
        /// <remarks>
        /// Purpose: Keep every attempt; a successful one moves the donation to Cancelled (void) or Reversal (refund); the claim is released.
        /// Request Flow: PaymentService.ReverseAsync() -> IPaymentRepository.RecordReversalAsync() -> Donor.usp_PaymentRefund_Manage.
        /// Repository Interaction: Donor.usp_PaymentRefund_Manage ActionId 2.
        /// Response Details: The outcome, the attempt and the donation's status after it.
        /// </remarks>
        /// <param name="input">The claimed attempt and MattMoney's answer.</param>
        /// <returns>The outcome.</returns>
        Task<PaymentReversalResult> RecordReversalAsync(PaymentReversalSaveDTO input);

        #endregion POST Methods
    }
}
