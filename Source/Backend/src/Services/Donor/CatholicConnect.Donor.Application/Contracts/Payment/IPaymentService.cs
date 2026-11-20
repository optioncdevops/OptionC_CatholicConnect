namespace CatholicConnect.Donor.Application.Contracts.Payment
{
    /// <summary>
    /// Service contract of the provider callbacks of the Donor microservice (POST Payment/Callback).
    /// Responsibility:
    /// - Declares the signature check of a callback and the record of a signed callback, and wraps every outcome in ResultArgs.
    /// </summary>
    public interface IPaymentService
    {
        #region POST Methods

        /// <summary>
        /// Checks the signature of a callback before its body is bound.
        /// </summary>
        /// <remarks>
        /// Purpose: Refuse an unsigned or wrongly signed callback with 401 (legacy api/UpdatePaymentStatus was anonymous and unsigned, defect 2).
        /// Request Flow: PaymentSignatureFilter -> IPaymentService.CheckSignature() -> IPaymentGateway.VerifyCallback().
        /// Validation Details: The signature header and the raw body.
        /// Business Logic: The gateway decides; a refusal is logged without the body.
        /// Repository Interaction: None.
        /// Response Details: Success, or UnAuthorized "Invalid Signature.".
        /// </remarks>
        /// <param name="signature">The signature header, or null.</param>
        /// <param name="body">The raw body.</param>
        /// <returns>ResultArgs with the decision.</returns>
        ResultArgs CheckSignature(string? signature, string body);

        /// <summary>
        /// Records a signed callback and applies it once.
        /// </summary>
        /// <remarks>
        /// Purpose: The settlement callback of the provider.
        /// Request Flow: PaymentController.Callback() -> IPaymentService.RecordCallbackAsync() -> IPaymentRepository.RecordCallbackAsync().
        /// Validation Details: The signature was checked and PaymentCallbackDTOValidator ran before the action.
        /// Business Logic: Idempotent per reference and status; forward transitions only.
        /// Repository Interaction: Calls IPaymentRepository.RecordCallbackAsync().
        /// Response Details: Success "Payment Status Updated." or "Payment Status Already Received.", NotFound, UnprocessableEntity, or
        /// InternalServerError.
        /// </remarks>
        /// <param name="input">The callback.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RecordCallbackAsync(PaymentCallbackDTO input);

        /// <summary>
        /// Applies a signed MattMoney settings push to an organisation (contract 6).
        /// </summary>
        /// <remarks>
        /// Purpose: MattMoney tells whether an organisation is active and which methods it takes (legacy anonymous api/MattMoneySettings).
        /// Request Flow: PaymentController.OrganizationSettings() -> IPaymentService.ApplyOrganizationSettingsAsync() -> IPaymentProviderRepository.
        /// Validation Details: The signature was checked and PaymentOrganizationSettingsDTOValidator ran before the action.
        /// Business Logic: Matched on both the organisation and MattMoney's id; the organisation can take payments only when active with a method.
        /// Repository Interaction: Calls IPaymentProviderRepository.ApplyOrganizationSettingsAsync().
        /// Response Details: Success "Organization Payment Settings Updated.", NotFound, or InternalServerError.
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ApplyOrganizationSettingsAsync(PaymentOrganizationSettingsDTO input);

        #endregion POST Methods
    }
}
