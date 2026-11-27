namespace CatholicConnect.Donor.Application.Services.Subscription
{
    /// <summary>
    /// Business-logic implementation of ISubscriptionService for the Donor microservice.
    /// Service Responsibility:
    /// - Calls ISubscriptionRepository (which passes the caller of the token), maps the outcome codes of the procedure (GroupOutcome) to a
    ///   status and a catalog message, serves the organisation logos (Donor's own file through IFileHandlerService; a file that is not in Donor's folder was
    ///   uploaded in the Acutis portal and is fetched through IAcutisLogoClient), and owns every ResultArgs.
    /// </summary>
    public class SubscriptionService(ISubscriptionRepository repository, IFileHandlerService fileHandler, IAcutisLogoClient acutisLogoClient, IPaymentGateway gateway, UserContextData userContext, ILogger<SubscriptionService> logger): ISubscriptionService
    {
        #region GET Methods

        /// <summary>
        /// Returns the caller's organisations and joined groups with their subscription.
        /// </summary>
        /// <remarks>
        /// Purpose: The Subscribe page (legacy GetDMSSubscriptionDetails ActionId 1 with the donor from the browser).
        /// Request Flow: SubscriptionController.GetList() -> SubscriptionService.GetListAsync() -> ISubscriptionRepository.GetListAsync().
        /// Validation Details: None.
        /// Business Logic: Each organisation card carries "Paid" (the donor's counted organisation donations, Donor.fn_OrganizationDonation) and
        /// CanDonate = the organisation's DMS access and IPaymentGateway.CanPay(the organisation's provider set-up and the donor's account); the
        /// set-up itself is never sent (legacy defect 21: gift estimates of the token organisation only; the MattMoney id in the link).
        /// Repository Interaction: Calls ISubscriptionRepository.GetListAsync() (Donor.usp_Subscription_Manage ActionId 1, script 022).
        /// Response Details: Success with "Data Retrieved Successfully." and { organizations, groups }; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the lists.</returns>
        public async Task<ResultArgs> GetListAsync()
        {
            var result = new ResultArgs();
            try
            {
                var lists = await repository.GetListAsync();
                foreach (var organization in lists.Organizations)
                {
                    organization.CanDonate = organization.HasDmsAccess && gateway.CanPay(new PaymentSetupResult { OrganizationId = organization.OrganizationId, ProviderOrganizationId = organization.ProviderOrganizationId, ProviderUserId = organization.ProviderUserId });
                }

                result.ResultData = lists;
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetSubscriptionsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the history of one of the caller's organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: View History of an organisation card (legacy GetOrganizationHistory).
        /// Request Flow: SubscriptionController.GetOrganizationHistory() -> SubscriptionService.GetOrganizationHistoryAsync() -> ISubscriptionRepository.GetOrganizationHistoryAsync().
        /// Validation Details: None.
        /// Business Logic: An organisation that is not one of the caller's accepted organisations is NotFound.
        /// Repository Interaction: Calls ISubscriptionRepository.GetOrganizationHistoryAsync() (Donor.usp_Subscription_Manage ActionId 2).
        /// Response Details: Success with { referredBy, referredOn, joinedOn }; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>ResultArgs with the history.</returns>
        public async Task<ResultArgs> GetOrganizationHistoryAsync(int organizationId)
        {
            return await HistoryAsync(() => repository.GetOrganizationHistoryAsync(organizationId));
        }

        /// <summary>
        /// Returns the history of one of the caller's groups.
        /// </summary>
        /// <remarks>
        /// Purpose: View History of a group card (legacy GetDMSSubscriptionDetails ActionId 2).
        /// Request Flow: SubscriptionController.GetGroupHistory() -> SubscriptionService.GetGroupHistoryAsync() -> ISubscriptionRepository.GetGroupHistoryAsync().
        /// Validation Details: None.
        /// Business Logic: A group without a row of the caller is NotFound.
        /// Repository Interaction: Calls ISubscriptionRepository.GetGroupHistoryAsync() (Donor.usp_Subscription_Manage ActionId 3).
        /// Response Details: Success with { referredBy, referredOn, joinedOn }; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>ResultArgs with the history.</returns>
        public async Task<ResultArgs> GetGroupHistoryAsync(int groupId)
        {
            return await HistoryAsync(() => repository.GetGroupHistoryAsync(groupId));
        }

        /// <summary>
        /// Returns the logo of one of the caller's organisations as a file.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo of an organisation card (legacy: the logo path in the page); the browser never receives a path.
        /// Request Flow: SubscriptionController.GetLogo() -> SubscriptionService.GetLogoAsync() -> ISubscriptionRepository.GetLogoFileNameAsync(), then
        /// IFileHandlerService.GetFileAsync() and, when Donor's folder has no such file, IAcutisLogoClient.GetLogoAsync().
        /// Validation Details: None.
        /// Business Logic: An organisation that is not the caller's, or one without a logo, is NotFound. The file named by dbo.Organizations.Logo is read from
        /// DonorFilePaths.OrganizationLogoFolder; the media type follows the extension. The Acutis portal writes the same column and keeps its files in its own folder
        /// (owner decision 2026-11-26), so a name that is not in Donor's folder is fetched from the ParishAcutis API; when that fails too (not found, setting off,
        /// transport failure or time-out) it is logged and the answer is NotFound.
        /// Repository Interaction: Calls ISubscriptionRepository.GetLogoFileNameAsync() (Donor.usp_Subscription_Manage ActionId 6).
        /// Response Details: Success with a FileDownloadResult; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>ResultArgs with the file.</returns>
        public async Task<ResultArgs> GetLogoAsync(int organizationId)
        {
            var result = new ResultArgs();
            try
            {
                var stored = await repository.GetLogoFileNameAsync(organizationId);
                string? fileName = stored?.FileName;
                byte[]? content = string.IsNullOrEmpty(fileName) ? null : await fileHandler.GetFileAsync(DonorFilePaths.OrganizationLogoFolder, fileName);
                FileDownloadResult? acutisLogo = null;
                if (!string.IsNullOrEmpty(fileName) && content is null)
                {
                    try
                    {
                        acutisLogo = await acutisLogoClient.GetLogoAsync(organizationId);
                    }
                    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
                    {
                        AppLogger.LogWarning(logger, ex, DonorLogMessages.AcutisLogoFailed, organizationId);
                    }

                    if (acutisLogo is null)
                    {
                        AppLogger.LogWarning(logger, null, DonorLogMessages.LogoFileMissing, organizationId);
                    }
                }

                if (acutisLogo is not null)
                {
                    result.ResultData = acutisLogo;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
                else if (string.IsNullOrEmpty(fileName) || content is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    string extension = Path.GetExtension(fileName).ToLowerInvariant();
                    string contentType = DonorFilePaths.JpegContentType;
                    if (string.Equals(extension, ImageUploadLimits.PngExtension, StringComparison.Ordinal))
                    {
                        contentType = DonorFilePaths.PngContentType;
                    }
                    else if (string.Equals(extension, ImageUploadLimits.GifExtension, StringComparison.Ordinal))
                    {
                        contentType = DonorFilePaths.GifContentType;
                    }

                    result.ResultData = new FileDownloadResult { Content = content, ContentType = contentType };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.LogoFailed, organizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Sets the caller's subscription to one of his organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: Subscribe / Unsubscribe of an organisation card (legacy UpdateOrgSubscription, a GET whose value the API inverted).
        /// Request Flow: SubscriptionController.SetOrganization() -> SubscriptionService.SetOrganizationAsync() -> ISubscriptionRepository.SetOrganizationAsync().
        /// Validation Details: OrganizationSubscriptionDTOValidator ran before the action.
        /// Business Logic: The value sent is the new value. Outcomes: Done Success "Subscribed Successfully." or "Unsubscribed Successfully."
        /// (legacy texts); NotFound (not an accepted organisation of the caller) NotFound.
        /// Repository Interaction: Calls ISubscriptionRepository.SetOrganizationAsync() (Donor.usp_Subscription_Manage ActionId 4).
        /// Response Details: Success; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The organisation and the new value.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetOrganizationAsync(OrganizationSubscriptionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            return await SetAsync(() => repository.SetOrganizationAsync(input), input.IsSubscribed);
        }

        /// <summary>
        /// Sets the caller's subscription to a group he joined.
        /// </summary>
        /// <remarks>
        /// Purpose: Subscribe / Unsubscribe of a group card (legacy UpdateGroupSubscription, by member id without a donor check).
        /// Request Flow: SubscriptionController.SetGroup() -> SubscriptionService.SetGroupAsync() -> ISubscriptionRepository.SetGroupAsync().
        /// Validation Details: GroupSubscriptionDTOValidator ran before the action.
        /// Business Logic: The value sent is the new value. Outcomes: Done Success; NotFound (no joined row of the caller) NotFound.
        /// Repository Interaction: Calls ISubscriptionRepository.SetGroupAsync() (Donor.usp_Subscription_Manage ActionId 5).
        /// Response Details: Success; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The group and the new value.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetGroupAsync(GroupSubscriptionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            return await SetAsync(() => repository.SetGroupAsync(input), input.IsSubscribed);
        }

        #endregion PUT Methods

        #region Helpers

        /// <summary>
        /// Reads a history row; no row is NotFound.
        /// </summary>
        /// <param name="read">The repository call.</param>
        /// <returns>ResultArgs with the history.</returns>
        private async Task<ResultArgs> HistoryAsync(Func<Task<SubscriptionHistoryResult?>> read)
        {
            var result = new ResultArgs();
            try
            {
                var history = await read();
                if (history is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    result.ResultData = history;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetSubscriptionsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Runs a subscription change and maps its outcome.
        /// </summary>
        /// <param name="write">The repository call.</param>
        /// <param name="isSubscribed">The new value (it picks the message).</param>
        /// <returns>ResultArgs with the outcome.</returns>
        private async Task<ResultArgs> SetAsync(Func<Task<SubscriptionSaveResult>> write, bool isSubscribed)
        {
            var result = new ResultArgs();
            try
            {
                var saved = await write();
                GroupService.ApplyOutcome(result, saved.Outcome, ErrorCodes.Success, isSubscribed ? DonorMessages.SubscribedSuccessfully : DonorMessages.UnsubscribedSuccessfully);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveSubscriptionFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion Helpers
    }
}
