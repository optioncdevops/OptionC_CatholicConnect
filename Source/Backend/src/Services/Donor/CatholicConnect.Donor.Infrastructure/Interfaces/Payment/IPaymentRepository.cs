namespace CatholicConnect.Donor.Infrastructure.Interfaces.Payment
{
    /// <summary>
    /// Repository interface of the payment statuses of online donations (Donor.usp_Payment_Manage, script 018) in the Donor microservice.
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
        /// Business Logic: Passes the reference, the status and the reason.
        /// Repository Interaction: Donor.usp_Payment_Manage ActionId 2 (DefaultNumber.Two).
        /// Response Details: The outcome row (Outcome, DonationId, PaymentStatusId, ProviderReference).
        /// </remarks>
        /// <param name="input">The callback.</param>
        /// <returns>The outcome.</returns>
        Task<PaymentApplyResult> RecordCallbackAsync(PaymentCallbackDTO input);

        #endregion POST Methods
    }
}
