namespace CatholicConnect.Donor.Application.Services.Payment
{
    /// <summary>
    /// Business-logic implementation of IPaymentService for the Donor microservice.
    /// Service Responsibility:
    /// - Checks the signature of a provider callback through IPaymentGateway and maps the outcome codes of Donor.usp_Payment_Manage ActionId 2
    ///   (GivingOutcome) to a status and a catalog message. A status changes only through the gateway's verified answer or a signed callback
    ///   (PHASE.md 1.1 Q4); the browser never sets one.
    /// </summary>
    public class PaymentService(IPaymentRepository repository, IPaymentProviderRepository providers, IPaymentGateway gateway, ILogger<PaymentService> logger): IPaymentService
    {
        #region POST Methods

        /// <summary>
        /// Checks the signature of a callback before its body is bound.
        /// </summary>
        /// <remarks>
        /// Purpose: Refuse an unsigned or wrongly signed callback with 401 (legacy defect 2).
        /// Request Flow: PaymentSignatureFilter -> PaymentService.CheckSignature() -> IPaymentGateway.VerifyCallback().
        /// Validation Details: The signature header and the raw body.
        /// Business Logic: IPaymentGateway.VerifyCallback decides; a refusal is logged as a warning without the body or the signature.
        /// Repository Interaction: None.
        /// Response Details: Success "Success.", or UnAuthorized "Invalid Signature.".
        /// </remarks>
        /// <param name="signature">The signature header, or null.</param>
        /// <param name="body">The raw body.</param>
        /// <returns>ResultArgs with the decision.</returns>
        public ResultArgs CheckSignature(string? signature, string body)
        {
            ArgumentNullException.ThrowIfNull(body);
            var result = new ResultArgs();
            if (gateway.VerifyCallback(signature, body))
            {
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.Success;
                return result;
            }

            AppLogger.LogWarning(logger, null, DonorLogMessages.PaymentSignatureRefused);
            result.StatusCode = ErrorCodes.UnAuthorized;
            result.StatusMessage = DonorMessages.PaymentSignatureInvalid;
            return result;
        }

        /// <summary>
        /// Records a signed callback and applies it once.
        /// </summary>
        /// <remarks>
        /// Purpose: The settlement callback of the provider (legacy dbo.UpdatePaymentStatus behind the anonymous api/UpdatePaymentStatus).
        /// Request Flow: PaymentController.Callback() -> PaymentService.RecordCallbackAsync() -> IPaymentRepository.RecordCallbackAsync().
        /// Validation Details: The signature was checked (PaymentSignatureFilter) and PaymentCallbackDTOValidator ran before the action.
        /// Business Logic: The donation is found by the reference, else by the echoed PaymentId of the echoed PartnerUserId (contract v2, script
        /// 042), and the reference is then stored on it. Outcomes: Done Success "Payment Status Updated."; Duplicate Success "Payment Status Already Received." (nothing
        /// changed: the same reference and status was applied before, or the donation already has the status); NotFound NotFound "No Record
        /// Found." (no donation has the reference; the call can be sent again); InvalidState UnprocessableEntity "The Payment Status Cannot Change
        /// From Its Current State."; any other code InternalServerError. An exception is InternalServerError (logged with the reference).
        /// Repository Interaction: Calls IPaymentRepository.RecordCallbackAsync() (Donor.usp_Payment_Manage ActionId 2).
        /// Response Details: ResultArgs with the PaymentApplyResult on Success.
        /// </remarks>
        /// <param name="input">The callback.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RecordCallbackAsync(PaymentCallbackDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var applied = await repository.RecordCallbackAsync(input);
                switch ((GivingOutcome)applied.Outcome)
                {
                    case GivingOutcome.Done:
                        result.ResultData = applied;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = DonorMessages.PaymentStatusUpdated;
                        break;
                    case GivingOutcome.Duplicate:
                        result.ResultData = applied;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = DonorMessages.PaymentStatusAlreadyReceived;
                        break;
                    case GivingOutcome.NotFound:
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        break;
                    case GivingOutcome.InvalidState:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DonorMessages.PaymentStatusInvalidState;
                        break;
                    case GivingOutcome.InvalidReference:
                    default:
                        result.StatusCode = ErrorCodes.InternalServerError;
                        result.StatusMessage = ErrorMessages.SaveFailed;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.PaymentCallbackFailed, input.ProviderReference);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Applies a signed MattMoney settings push to an organisation (contract 6).
        /// </summary>
        /// <remarks>
        /// Purpose: MattMoney tells whether an organisation is active and which methods it takes (legacy anonymous api/MattMoneySettings, which
        /// matched the row by the provider id alone, D-A.4).
        /// Request Flow: PaymentSignatureFilter -> PaymentController.OrganizationSettings() -> PaymentService.ApplyOrganizationSettingsAsync() ->
        /// IPaymentProviderRepository.ApplyOrganizationSettingsAsync().
        /// Validation Details: The signature was checked and PaymentOrganizationSettingsDTOValidator ran before the action.
        /// Business Logic: Done -> Success "Organization Payment Settings Updated." with CanPay; NotFound (the organisation is not registered with
        /// this MattMoney id) -> NotFound "No Record Found."; any other code -> InternalServerError "Failed To Save Record."; an exception ->
        /// InternalServerError (logged with the organisation).
        /// Repository Interaction: Calls IPaymentProviderRepository.ApplyOrganizationSettingsAsync() (Donor.usp_PaymentProvider_Manage ActionId 4).
        /// Response Details: ResultArgs with the PaymentOrganizationSettingsResult on Success.
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ApplyOrganizationSettingsAsync(PaymentOrganizationSettingsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var applied = await providers.ApplyOrganizationSettingsAsync(input);
                switch ((GivingOutcome)applied.Outcome)
                {
                    case GivingOutcome.Done:
                        result.ResultData = applied;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = DonorMessages.OrganizationPaymentSettingsUpdated;
                        break;
                    case GivingOutcome.NotFound:
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        break;
                    case GivingOutcome.InvalidState:
                    case GivingOutcome.Duplicate:
                    case GivingOutcome.InvalidReference:
                    default:
                        result.StatusCode = ErrorCodes.InternalServerError;
                        result.StatusMessage = ErrorMessages.SaveFailed;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.OrganizationSettingsFailed, input.PartnerOrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
