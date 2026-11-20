namespace CatholicConnect.Donor.Infrastructure.Interfaces.Payment
{
    /// <summary>
    /// Repository interface of the payment statuses of online donations (Donor.usp_Payment_Manage, script 019) in the Donor microservice.
    /// Repository Responsibility:
    /// - Declares the two writes of a payment status: a gateway result for a donation the API has just saved, and a signed callback.
    /// </summary>
    public interface IPaymentRepository
    {
        #region POST Methods

        /// <summary>
        /// Applies a gateway result to one donation (forward transitions only).
        /// </summary>
        /// <remarks>
        /// Purpose: Record the answer of IPaymentGateway for a one-time donation (legacy Donor.UpdatePaymentInfo, called from the browser's return).
        /// Request Flow: GivingService -> IPaymentRepository.ApplyResultAsync() -> SQL Server.
        /// Validation Details: None; the values come from the gateway.
        /// Business Logic: Passes the donation, the status, the reference and the reason.
        /// Repository Interaction: Donor.usp_Payment_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The outcome row (Outcome, DonationId, PaymentStatusId, ProviderReference).
        /// </remarks>
        /// <param name="input">The donation and the gateway result.</param>
        /// <returns>The outcome.</returns>
        Task<PaymentApplyResult> ApplyResultAsync(PaymentApplyDTO input);

        /// <summary>
        /// Records a signed provider callback and applies it once (idempotent per reference and status).
        /// </summary>
        /// <remarks>
        /// Purpose: The settlement callback (legacy dbo.UpdatePaymentStatus behind the anonymous, unsigned api/UpdatePaymentStatus).
        /// Request Flow: PaymentService -> IPaymentRepository.RecordCallbackAsync() -> SQL Server.
        /// Validation Details: None; the signature was checked and PaymentCallbackDTOValidator ran before the action.
        /// Business Logic: Passes the reference, the status, the reason and the echoed donation and payer (found by reference, else by donation, script 042).
        /// Repository Interaction: Donor.usp_Payment_Manage ActionId 2 (DefaultNumber.Two).
        /// Response Details: The outcome row (Outcome, DonationId, PaymentStatusId, ProviderReference).
        /// </remarks>
        /// <param name="input">The callback.</param>
        /// <returns>The outcome.</returns>
        Task<PaymentApplyResult> RecordCallbackAsync(PaymentCallbackDTO input);

        /// <summary>
        /// Records a verified hosted-page return of the signed-in caller (contract 2).
        /// </summary>
        /// <remarks>
        /// Purpose: Store the payer's MattMoney id and the payment's reference (legacy Donor.UpdatePaymentInfo and dbo.UpdateMMUserId, anonymous).
        /// Request Flow: PaymentAccountService -> IPaymentRepository.RecordReturnAsync() -> SQL Server.
        /// Validation Details: None; the signature and its age were checked by the service.
        /// Business Logic: The caller is UserContextData.UserId; only his own donation is touched.
        /// Repository Interaction: Donor.usp_Payment_Manage ActionId 3 (DefaultNumber.Three).
        /// Response Details: The outcome row (Outcome, DonationId, PaymentStatusId, ProviderReference).
        /// </remarks>
        /// <param name="input">The verified return.</param>
        /// <returns>The outcome.</returns>
        Task<PaymentApplyResult> RecordReturnAsync(PaymentReturnApplyDTO input);

        /// <summary>
        /// Claims the due automatic instalments of one run of the daily job.
        /// </summary>
        /// <remarks>
        /// Purpose: Donor owns the recurring schedule and charges it itself (contract 3; the legacy MattMoney-side scheduler is not ported).
        /// Request Flow: RecurringChargeService -> IPaymentRepository.ClaimDueInstalmentsAsync() -> SQL Server.
        /// Validation Details: None; the values come from RecurringCharge settings.
        /// Business Logic: Each claimed row is stamped in the same statement, so a second run or instance never claims it the same day.
        /// Repository Interaction: Donor.usp_Payment_Manage ActionId 4 (DefaultNumber.Four).
        /// Response Details: The claimed instalments, oldest first.
        /// </remarks>
        /// <param name="query">The day, the oldest date and the batch size.</param>
        /// <returns>The claimed instalments.</returns>
        Task<List<DueInstalmentResult>> ClaimDueInstalmentsAsync(RecurringChargeQueryDTO query);

        #endregion POST Methods
    }
}
