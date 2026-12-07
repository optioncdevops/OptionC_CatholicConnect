namespace CatholicConnect.ParishAcutis.Application.Services.Organization
{
    /// <summary>
    /// Business-logic implementation of IOrganizationPaymentService for the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Keeps the MattMoney set-up of a Donor and Event organisation (owner decision 2026-12-01, moved from Donor's Payment Settings page): MattMoney's id, the Organization Key
    ///   (checked with MattMoney, stored only encrypted under MattMoney:OrgKeyEncryptionKey, never answered or logged), the Application Key and the methods it takes. The
    ///   Donor API reads the keys with the same passphrase. Saving mirrors dbo.MattMoneyDetails, which Donor and Event read as "can take payments".
    /// </summary>
    public class OrganizationPaymentService(IOrganizationPaymentRepository repository, IMattMoneyKeyClient mattMoneyClient, IOptions<MattMoneySetting> mattMoney, UserContextData userContext, ILogger<OrganizationPaymentService> logger): IOrganizationPaymentService
    {
        #region GET Methods

        /// <summary>
        /// Returns the payment settings of an organisation (never a key, only whether one is stored).
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Payment Settings tab.
        /// Request Flow: OrganizationPaymentController.GetOrganizationPayment() -> OrganizationPaymentService.GetOrganizationPaymentAsync() -> IOrganizationPaymentRepository.GetOrganizationPaymentAsync().
        /// Validation Details: The request must carry a user; the id must be positive.
        /// Business Logic: An unknown organisation answers NotFound "No Record Found.".
        /// Repository Interaction: dbo.usp_OrganizationPayment_Manage ActionId 2.
        /// Response Details: Success "Data Retrieved Successfully." with the OrganizationPaymentResult; UnAuthorized; BadRequest; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="organizationId">The organisation identifier.</param>
        /// <returns>ResultArgs with the settings.</returns>
        public async Task<ResultArgs> GetOrganizationPaymentAsync(int organizationId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (organizationId <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    var settings = await repository.GetOrganizationPaymentAsync(organizationId);
                    result.StatusCode = settings is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = settings is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = settings;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetOrganizationPaymentFailed, organizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the payment settings of an organisation: MattMoney's id, the keys (a new Organization Key checked with MattMoney first) and the methods.
        /// </summary>
        /// <remarks>
        /// Purpose: After MattMoney registered the organisation and issued its keys, the Acutis user enters them once for every product (Donor now, Event later).
        /// Request Flow: OrganizationPaymentController.SaveOrganizationPayment() -> OrganizationPaymentService.SaveOrganizationPaymentAsync() -> IMattMoneyKeyClient.CheckOrganizationKeyAsync()
        /// -> IOrganizationPaymentRepository.SaveOrganizationPaymentAsync().
        /// Validation Details: OrganizationPaymentDTOValidator ran before the action (organisation and MattMoney id above 0, key lengths); the request must carry a user.
        /// Business Logic: (1) MattMoney:BaseUrl empty or MattMoney:OrgKeyEncryptionKey not 32 to 128 characters is a configuration fault -> InternalServerError "The MattMoney
        /// Settings Are Incomplete." (logged, nothing saved). (2) A new Organization Key MattMoney does not accept -> UnprocessableEntity "The Organization Key Was Not Accepted By
        /// MattMoney."; MattMoney not reachable -> 503 "The Payment Provider Is Not Available. Please Try Again Later." (logged); an empty key keeps the stored one and is not
        /// checked. (3) Saved: done -> Created "Saved Successfully." with CanPay; another organisation holds the MattMoney id -> Conflict "The Payment Provider Id Belongs To
        /// Another Organization."; unknown organisation -> NotFound "No Record Found."; an exception -> InternalServerError (logged without the keys).
        /// Repository Interaction: dbo.usp_OrganizationPayment_Manage ActionId 3.
        /// Response Details: ResultArgs with the OrganizationPaymentSaveResult on success.
        /// </remarks>
        /// <param name="input">The organisation and its settings.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveOrganizationPaymentAsync(OrganizationPaymentDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var setting = mattMoney.Value;
                string? orgKey = string.IsNullOrWhiteSpace(input.OrgKey) ? null : input.OrgKey.Trim();
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (!setting.IsConfigured)
                {
                    AppLogger.LogError(logger, null, ParishAcutisLogMessages.OrganizationPaymentSettingsMissing, input.OrganizationId);
                    result.StatusCode = ErrorCodes.InternalServerError;
                    result.StatusMessage = OrganizationMessages.PaymentSettingsIncomplete;
                }
                else if (orgKey is not null && !await mattMoneyClient.CheckOrganizationKeyAsync(orgKey))
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = OrganizationMessages.OrgKeyNotAccepted;
                }
                else
                {
                    var saved = await repository.SaveOrganizationPaymentAsync(new OrganizationPaymentSaveDTO { OrganizationId = input.OrganizationId, ProviderOrganizationId = input.ProviderOrganizationId, OrgKey = orgKey, AppKey = string.IsNullOrWhiteSpace(input.AppKey) ? null : input.AppKey.Trim(), IsCardEnabled = input.IsCardEnabled, IsAchEnabled = input.IsAchEnabled, EncryptionKey = setting.OrgKeyEncryptionKey });
                    switch ((OrganizationPaymentOutcome)saved.Outcome)
                    {
                        case OrganizationPaymentOutcome.Saved:
                            result.ResultData = saved;
                            result.StatusCode = ErrorCodes.Created;
                            result.StatusMessage = ErrorMessages.SavedSuccessfully;
                            break;
                        case OrganizationPaymentOutcome.ProviderIdTaken:
                            result.StatusCode = ErrorCodes.Conflict;
                            result.StatusMessage = OrganizationMessages.PaymentIdTaken;
                            break;
                        case OrganizationPaymentOutcome.NotFound:
                            result.StatusCode = ErrorCodes.NotFound;
                            result.StatusMessage = ErrorMessages.NoRecordFound;
                            break;
                        default:
                            result.StatusCode = ErrorCodes.InternalServerError;
                            result.StatusMessage = ErrorMessages.SaveFailed;
                            break;
                    }
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.MattMoneyUnavailable, input.OrganizationId);
                result.StatusCode = ParishAcutisErrorCodes.ServiceUnavailable;
                result.StatusMessage = OrganizationMessages.PaymentProviderUnavailable;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.SaveOrganizationPaymentFailed, input.OrganizationId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
