namespace CatholicConnect.Donor.Application.Services.SurveyShare
{
    /// <summary>
    /// Business-logic implementation of ISurveyShareService for the Donor microservice (owner answer Q2, D-B.19).
    /// Service Responsibility:
    /// - Send Survey: resolves the recipients, creates one opaque random token per new recipient (32 bytes from RandomNumberGenerator, URL-safe
    ///   Base64, as EventShareService) and hands only their SHA-256 hashes to the repository (the legacy link carried the survey id in clear,
    ///   defect 16); mail is off, so the service logs that it would send (the count and the user only: never an address or a token).
    /// - The anonymous resolve of a link (one generic answer for any link that is not valid) and the open after sign-in (the recipient only).
    ///   The Donor service has no rate limiter yet (as phase 4), so the anonymous resolve is not rate limited (LOG.md, phase 8).
    /// </summary>
    public class SurveyShareService(ISurveyShareRepository repository, UserContextData userContext, ILogger<SurveyShareService> logger): ISurveyShareService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the donors a survey can be sent to.
        /// </summary>
        /// <remarks>
        /// Purpose: The donor list of Send Survey (legacy fetch-survey-sharedetails: the organisation from the browser, the whole list).
        /// Request Flow: SurveyShareController.GetDonors() -> SurveyShareService.GetDonorsAsync() -> ISurveyShareRepository.GetDonorsAsync().
        /// Validation Details: SurveySharePickerQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given; a survey out of scope gives an empty page.
        /// Repository Interaction: Calls ISurveyShareRepository.GetDonorsAsync() (Donor.usp_SurveyShare_Manage ActionId 1).
        /// Response Details: Success "Data Retrieved Successfully." with the PagedResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The survey, paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetDonorsAsync(SurveySharePickerQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetDonorsAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SurveyShareFailed, query.SurveyId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the groups a survey can be sent to.
        /// </summary>
        /// <remarks>
        /// Purpose: The group list of Send Survey.
        /// Request Flow: SurveyShareController.GetGroups() -> SurveyShareService.GetGroupsAsync() -> ISurveyShareRepository.GetGroupsAsync().
        /// Validation Details: SurveySharePickerQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given; a survey out of scope gives an empty page.
        /// Repository Interaction: Calls ISurveyShareRepository.GetGroupsAsync() (Donor.usp_SurveyShare_Manage ActionId 2).
        /// Response Details: Success "Data Retrieved Successfully." with the PagedResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The survey, paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetGroupsAsync(SurveySharePickerQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetGroupsAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SurveyShareFailed, query.SurveyId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Shares a survey with donors and groups: one non-guessable link per new recipient; mail is off.
        /// </summary>
        /// <remarks>
        /// Purpose: Send Survey (legacy share-survey: a GET, ids in clear in the link, the URL and the survey name from the browser inserted into
        /// the mail unencoded, the last send's result as the answer, defect 16).
        /// Request Flow: SurveyShareController.Share() -> SurveyShareService.ShareAsync() -> ISurveyShareRepository.GetRecipientsAsync() and ShareAsync().
        /// Validation Details: SurveyShareDTOValidator ran before the action (0 to 100 distinct donors, 0 to 50 distinct groups, at least one).
        /// Business Logic: The recipients are resolved first (the chosen donors and the joined, subscribed members of the chosen groups, not
        /// shared yet); NotFound (the survey, a donor or a group out of scope) -> NotFound "No Record Found." and nothing is saved. Then a token of
        /// EventShareLimits.TokenByteLength random bytes per recipient, only its SHA-256 hash stored, and the share saved in one transaction.
        /// Links stored -> Created "Survey Shared. Mail Is Off, So No Email Was Sent." with the count, and a log line with the count and the user
        /// (never an address or a token); no new recipient -> Success "This Survey Is Already Shared With The Selected Donors." (new groups are
        /// still recorded); any other code -> InternalServerError "Failed To Save Record.".
        /// Repository Interaction: Calls ISurveyShareRepository.GetRecipientsAsync() (ActionId 3) and ShareAsync() (Donor.usp_SurveyShare_Manage ActionId 4).
        /// Response Details: ResultArgs with the SurveyShareSaveResult on success, else no data.
        /// </remarks>
        /// <param name="input">The survey, the donors and the groups.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ShareAsync(SurveyShareDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var recipients = await repository.GetRecipientsAsync(input);
                if ((SurveyOutcome)recipients.Outcome != SurveyOutcome.Done)
                {
                    result.StatusCode = (SurveyOutcome)recipients.Outcome == SurveyOutcome.NotFound ? ErrorCodes.NotFound : ErrorCodes.InternalServerError;
                    result.StatusMessage = (SurveyOutcome)recipients.Outcome == SurveyOutcome.NotFound ? ErrorMessages.NoRecordFound : ErrorMessages.SaveFailed;
                    return result;
                }

                var save = new SurveyShareSaveDTO { SurveyId = input.SurveyId, GroupIds = input.GroupIds };
                foreach (int donorId in recipients.DonorIds)
                {
                    string token = CommonMethods.ToBase64Url(Convert.ToBase64String(RandomNumberGenerator.GetBytes(EventShareLimits.TokenByteLength)));
                    save.Recipients.Add(new SurveyShareRecipientDTO { DonorId = donorId, TokenHash = HashEncryption.Sha256Hex(token) });
                }

                var saved = await repository.ShareAsync(save);
                var outcome = (SurveyOutcome)saved.Outcome;
                if (outcome == SurveyOutcome.Done && saved.RecipientCount > 0)
                {
                    AppLogger.LogInformation(logger, null, DonorLogMessages.SurveyShareMailNotSent, saved.RecipientCount, userContext.UserId);
                    result.ResultData = saved;
                    result.StatusCode = ErrorCodes.Created;
                    result.StatusMessage = DonorMessages.SurveyShared;
                }
                else if (outcome == SurveyOutcome.Done)
                {
                    result.ResultData = saved;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = DonorMessages.SurveyAlreadyShared;
                }
                else if (outcome == SurveyOutcome.NotFound)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    result.StatusCode = ErrorCodes.InternalServerError;
                    result.StatusMessage = ErrorMessages.SaveFailed;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SurveyShareFailed, input.SurveyId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Resolves a survey link to the survey title and the organisation name (anonymous).
        /// </summary>
        /// <remarks>
        /// Purpose: The landing /survey/{token} before sign-in (legacy: Login/index kept the survey id from the link in clear).
        /// Request Flow: SurveyShareController.Resolve() -> SurveyShareService.ResolveAsync() -> ISurveyShareRepository.ResolveAsync().
        /// Validation Details: ShareTokenDTOValidator ran before the action (not empty, at most 64 characters).
        /// Business Logic: The SHA-256 hash of the token is looked up; an unknown, malformed or no longer valid link (survey or event deleted, share
        /// removed) answers NotFound "This Link Is Not Valid Or Has Expired." in every case, so a link cannot be probed. Only the two names.
        /// Repository Interaction: Calls ISurveyShareRepository.ResolveAsync() (Donor.usp_SurveyShare_Manage ActionId 5).
        /// Response Details: Success "Data Retrieved Successfully." with the SurveyShareResolveResult; NotFound; InternalServerError (logged without the token).
        /// </remarks>
        /// <param name="input">The token.</param>
        /// <returns>ResultArgs with the names.</returns>
        public async Task<ResultArgs> ResolveAsync(ShareTokenDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var names = await repository.ResolveAsync(HashEncryption.Sha256Hex(input.Token.Trim()));
                result.ResultData = names;
                result.StatusCode = names is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                result.StatusMessage = names is null ? DonorMessages.ShareLinkInvalid : ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ResolveSurveyShareFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Opens a survey link for its recipient.
        /// </summary>
        /// <remarks>
        /// Purpose: The landing after sign-in (legacy: DonorSurvey?SurveyId rendered nothing, defect 9); the page then opens the survey for the
        /// survey's event.
        /// Request Flow: SurveyShareController.Open() -> SurveyShareService.OpenAsync() -> ISurveyShareRepository.OpenAsync().
        /// Validation Details: ShareTokenDTOValidator ran before the action.
        /// Business Logic: A valid link whose recipient is the caller -> Success "Data Retrieved Successfully." with the survey and event (the
        /// share is marked read); any other case -> NotFound "This Link Is Not Valid Or Has Expired.".
        /// Repository Interaction: Calls ISurveyShareRepository.OpenAsync() (Donor.usp_SurveyShare_Manage ActionId 6).
        /// Response Details: ResultArgs with the SurveyShareOpenResult, or no data; InternalServerError (logged without the token).
        /// </remarks>
        /// <param name="input">The token.</param>
        /// <returns>ResultArgs with the survey and event.</returns>
        public async Task<ResultArgs> OpenAsync(ShareTokenDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var opened = await repository.OpenAsync(HashEncryption.Sha256Hex(input.Token.Trim()));
                result.ResultData = opened;
                result.StatusCode = opened is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                result.StatusMessage = opened is null ? DonorMessages.ShareLinkInvalid : ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.OpenSurveyShareFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
