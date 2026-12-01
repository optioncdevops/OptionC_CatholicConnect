namespace CatholicConnect.Donor.Application.Services.Payment
{
    /// <summary>
    /// Business-logic implementation of IPaymentSettingsService for the Donor microservice.
    /// Service Responsibility:
    /// - Keeps the MattMoney set-up of the signed-in Admin's organisation (UserContextData.OrganizationId): MattMoney's id, the OrgKey (checked with
    ///   MattMoney, stored only encrypted under MattMoney:OrgKeyEncryptionKey, never answered or logged) and the methods it takes. Saving it mirrors
    ///   dbo.MattMoneyDetails, which every form and list reads as "can take payments".
    /// </summary>
    public class PaymentSettingsService(IPaymentProviderRepository providers, IPaymentGateway gateway, IOptions<MattMoneySetting> mattMoney, UserContextData userContext, ILogger<PaymentSettingsService> logger): IPaymentSettingsService
    {
        #region GET Methods

        /// <summary>
        /// Reads the Payment Settings of the signed-in Admin's organisation (never the key).
        /// </summary>
        /// <remarks>
        /// Purpose: The Payment Settings page.
        /// Request Flow: PaymentSettingsController.Get() -> PaymentSettingsService.GetSettingsAsync() -> IPaymentProviderRepository.GetSettingsAsync().
        /// Validation Details: None; the organisation is the token's.
        /// Business Logic: Found -> Success "Success." (HasOrgKey tells whether a key is stored); no organisation -> NotFound "No Record Found."; an
        /// exception -> InternalServerError (logged).
        /// Repository Interaction: Donor.usp_PaymentProvider_Manage ActionId 2.
        /// Response Details: ResultArgs with the PaymentSettingsResult.
        /// </remarks>
        /// <returns>ResultArgs with the settings.</returns>
        public async Task<ResultArgs> GetSettingsAsync()
        {
            var result = new ResultArgs();
            try
            {
                var settings = await providers.GetSettingsAsync();
                if (settings is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                    return result;
                }

                result.ResultData = settings;
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.Success;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.PaymentSettingsFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the Payment Settings of the signed-in Admin's organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: After MattMoney registered the organisation by hand and e-mailed its OrgKey, the Admin enters MattMoney's id and the key and
        /// chooses the methods (owner 2026-11-30).
        /// Request Flow: PaymentSettingsController.Save() -> PaymentSettingsService.SaveSettingsAsync() -> IPaymentGateway.CheckOrganizationKeyAsync() ->
        /// IPaymentProviderRepository.SaveSettingsAsync().
        /// Validation Details: PaymentSettingsDTOValidator ran before the action (MattMoney id above 0, key at most 200 characters).
        /// Business Logic: (1) MattMoney:OrgKeyEncryptionKey shorter than 32 characters is a configuration fault -> InternalServerError "The MattMoney
        /// Settings Are Incomplete." (logged). (2) A new key MattMoney's health check does not accept -> UnprocessableEntity "The Organization Key
        /// Was Not Accepted By MattMoney."; an empty key keeps the stored one. (3) Saved for UserContextData.OrganizationId: done -> Created "Saved
        /// Successfully." with CanPay; another organisation holds the MattMoney id -> Conflict "The Payment Provider Id Belongs To Another
        /// Organization."; no organisation -> NotFound "No Record Found."; an exception -> InternalServerError (logged without the key).
        /// Repository Interaction: Donor.usp_PaymentProvider_Manage ActionId 3.
        /// Response Details: ResultArgs with the PaymentOrganizationSettingsResult.
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveSettingsAsync(PaymentSettingsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                string passphrase = mattMoney.Value.OrgKeyEncryptionKey;
                if (string.IsNullOrEmpty(passphrase) || passphrase.Length < MattMoneySetting.EncryptionKeyMinLength)
                {
                    AppLogger.LogError(logger, null, DonorLogMessages.PaymentSettingsFailed, userContext.OrganizationId);
                    result.StatusCode = ErrorCodes.InternalServerError;
                    result.StatusMessage = DonorMessages.MattMoneySettingsInvalid;
                    return result;
                }

                string? orgKey = string.IsNullOrWhiteSpace(input.OrgKey) ? null : input.OrgKey.Trim();
                if (orgKey is not null && !await gateway.CheckOrganizationKeyAsync(orgKey))
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = DonorMessages.OrgKeyNotAccepted;
                    return result;
                }

                var saved = await providers.SaveSettingsAsync(new PaymentSettingsSaveDTO { OrganizationId = userContext.OrganizationId, ProviderOrganizationId = input.ProviderOrganizationId, OrgKey = orgKey, AppKey = string.IsNullOrWhiteSpace(input.AppKey) ? null : input.AppKey.Trim(), IsCardEnabled = input.IsCardEnabled, IsAchEnabled = input.IsAchEnabled, EncryptionKey = passphrase });
                switch ((GivingOutcome)saved.Outcome)
                {
                    case GivingOutcome.Done:
                        result.ResultData = saved;
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        break;
                    case GivingOutcome.InvalidState:
                        result.StatusCode = ErrorCodes.Conflict;
                        result.StatusMessage = DonorMessages.OrganizationPaymentIdTaken;
                        break;
                    case GivingOutcome.NotFound:
                    case GivingOutcome.Duplicate:
                    case GivingOutcome.InvalidReference:
                    default:
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.PaymentSettingsFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
