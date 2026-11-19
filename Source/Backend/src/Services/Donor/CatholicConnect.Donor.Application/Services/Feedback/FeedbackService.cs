namespace CatholicConnect.Donor.Application.Services.Feedback
{
    /// <summary>
    /// Business-logic implementation of IFeedbackService for the Donor microservice (PHASE.md 1.1 "Feedback (G7)", D-B.10, D-B.11).
    /// Service Responsibility:
    /// - Reads and writes donor feedback and the Admin's replies through IFeedbackRepository; the donor, the organisation and the replier are the
    ///   token's (in the repository), never a value of the request; maps the procedure outcomes to explicit statuses and catalogue messages.
    /// </summary>
    public class FeedbackService(IFeedbackRepository repository, UserContextData userContext, ILogger<FeedbackService> logger): IFeedbackService
    {
        #region GET Methods

        /// <summary>
        /// Returns the caller's organisations with the "Responded/Total" counts of his feedback.
        /// </summary>
        /// <remarks>
        /// Purpose: The Organization's select and the sections of the Feedback List (legacy getfeedback-donor dropped organisations without
        /// feedback and read memberships without the IsDeleted test, defect 17).
        /// Request Flow: FeedbackController.GetMyOrganizations() -> FeedbackService.GetMyOrganizationsAsync() -> IFeedbackRepository.GetMyOrganizationsAsync().
        /// Validation Details: None.
        /// Business Logic: Every organisation of the caller, 0 / 0 included.
        /// Repository Interaction: Calls IFeedbackRepository.GetMyOrganizationsAsync() (Donor.usp_Feedback_Manage ActionId 2).
        /// Response Details: Success "Data Retrieved Successfully." with the list; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the organisations.</returns>
        public async Task<ResultArgs> GetMyOrganizationsAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetMyOrganizationsAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.FeedbackFailed, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the fund-raising, not-deleted events of an organisation of the caller (a donor) or of the token's organisation (an Admin).
        /// </summary>
        /// <remarks>
        /// Purpose: The Events selects (legacy getfeedback-donor ActionId 2 and getfeedback-donoradmin table 1 listed deleted events, defect 19).
        /// Request Flow: FeedbackController.GetEvents() -> FeedbackService.GetEventsAsync() -> IFeedbackRepository.GetEventsAsync().
        /// Validation Details: FeedbackOrganizationKeyDTOValidator ran before the action.
        /// Business Logic: No list (the organisation is not one of the donor's) -> NotFound "No Record Found.".
        /// Repository Interaction: Calls IFeedbackRepository.GetEventsAsync() (Donor.usp_Feedback_Manage ActionId 3).
        /// Response Details: Success "Data Retrieved Successfully." with the events; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The organisation.</param>
        /// <returns>ResultArgs with the events.</returns>
        public async Task<ResultArgs> GetEventsAsync(FeedbackOrganizationKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var result = new ResultArgs();
            try
            {
                var events = await repository.GetEventsAsync(key);
                result.ResultData = events;
                result.StatusCode = events is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                result.StatusMessage = events is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.FeedbackFailed, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the caller's own feedback.
        /// </summary>
        /// <remarks>
        /// Purpose: The Feedback List of Add Feedback (legacy: the whole list concatenated into HTML unencoded, defect 21).
        /// Request Flow: FeedbackController.GetMine() -> FeedbackService.GetMineAsync() -> IFeedbackRepository.GetMineAsync().
        /// Validation Details: MyFeedbackQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given; an empty page is a success.
        /// Repository Interaction: Calls IFeedbackRepository.GetMineAsync() (Donor.usp_Feedback_Manage ActionId 4).
        /// Response Details: Success "Data Retrieved Successfully." with the PagedResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and the organisation.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetMineAsync(MyFeedbackQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetMineAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.FeedbackFailed, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the donors with feedback to the Admin's organisation in the filter.
        /// </summary>
        /// <remarks>
        /// Purpose: The donor cards of the Admin's Feedback page (legacy: the headers counted over all dates while the rows used today, defect 18).
        /// Request Flow: FeedbackController.GetDonorSummary() -> FeedbackService.GetDonorSummaryAsync() -> IFeedbackRepository.GetDonorSummaryAsync().
        /// Validation Details: FeedbackFilterQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given; the dates apply to the counts.
        /// Repository Interaction: Calls IFeedbackRepository.GetDonorSummaryAsync() (Donor.usp_Feedback_Manage ActionId 5).
        /// Response Details: Success "Data Retrieved Successfully." with the PagedResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and the filters.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetDonorSummaryAsync(FeedbackFilterQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetDonorSummaryAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.FeedbackFailed, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the feedback of the Admin's organisation in the filter.
        /// </summary>
        /// <remarks>
        /// Purpose: The feedback rows of a donor card ("added by" is the poster, legacy defect 18).
        /// Request Flow: FeedbackController.GetList() -> FeedbackService.GetListAsync() -> IFeedbackRepository.GetListAsync().
        /// Validation Details: FeedbackFilterQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given.
        /// Repository Interaction: Calls IFeedbackRepository.GetListAsync() (Donor.usp_Feedback_Manage ActionId 6).
        /// Response Details: Success "Data Retrieved Successfully." with the PagedResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and the filters.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetListAsync(FeedbackFilterQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetListAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.FeedbackFailed, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the donors who posted feedback to the Admin's organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donor List filter (legacy getfeedback-donoradmin table 3).
        /// Request Flow: FeedbackController.GetDonors() -> FeedbackService.GetDonorsAsync() -> IFeedbackRepository.GetDonorsAsync().
        /// Validation Details: None.
        /// Business Logic: None beyond the read.
        /// Repository Interaction: Calls IFeedbackRepository.GetDonorsAsync() (Donor.usp_Feedback_Manage ActionId 7).
        /// Response Details: Success "Data Retrieved Successfully." with the donors; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the donors.</returns>
        public async Task<ResultArgs> GetDonorsAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetDonorsAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.FeedbackFailed, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a feedback of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of Add Feedback (legacy "Saved Successfully." / "Saved Failed.", a GET with every id from the browser, defects 1, 5, 17).
        /// Request Flow: FeedbackController.Save() -> FeedbackService.SaveAsync() -> IFeedbackRepository.SaveAsync().
        /// Validation Details: FeedbackDTOValidator ran before the action (organisation, optional event, type 1 to 3, text 1 to 500).
        /// Business Logic: Outcome Done -> Created "Saved Successfully." with the new id; NotFound (the organisation is not the caller's, or the
        /// event is not a fund-raising, not-deleted event of it) -> NotFound "No Record Found."; any other code -> InternalServerError "Failed To
        /// Save Record.".
        /// Repository Interaction: Calls IFeedbackRepository.SaveAsync() (Donor.usp_Feedback_Manage ActionId 1).
        /// Response Details: ResultArgs with the FeedbackSaveResult on Done, else no data.
        /// </remarks>
        /// <param name="input">The feedback.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveAsync(FeedbackDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.SaveAsync(input);
                var outcome = (FeedbackOutcome)saved.Outcome;
                if (outcome == FeedbackOutcome.Done)
                {
                    result.ResultData = saved;
                    result.StatusCode = ErrorCodes.Created;
                    result.StatusMessage = ErrorMessages.SavedSuccessfully;
                }
                else if (outcome == FeedbackOutcome.NotFound)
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
                AppLogger.LogError(logger, ex, DonorLogMessages.FeedbackFailed, userContext.UserId, input.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Saves the Admin's reply to a feedback of his organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Reply (legacy "Replied Successfully." / "Replied Failed.", any number of replies, no organisation check, defect 18).
        /// Request Flow: FeedbackController.Reply() -> FeedbackService.ReplyAsync() -> IFeedbackRepository.ReplyAsync().
        /// Validation Details: FeedbackReplyDTOValidator ran before the action (feedback, reply 1 to 500).
        /// Business Logic: Outcome Done -> Success "Replied Successfully."; NotFound (a feedback of another organisation) -> NotFound "No Record
        /// Found."; AlreadyReplied -> Conflict "This Feedback Is Already Replied."; any other code -> InternalServerError "Failed To Save Record.".
        /// Repository Interaction: Calls IFeedbackRepository.ReplyAsync() (Donor.usp_Feedback_Manage ActionId 8).
        /// Response Details: ResultArgs without data.
        /// </remarks>
        /// <param name="input">The feedback and the reply.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ReplyAsync(FeedbackReplyDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var outcome = (FeedbackOutcome)(await repository.ReplyAsync(input)).Outcome;
                if (outcome == FeedbackOutcome.Done)
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = DonorMessages.FeedbackReplied;
                }
                else if (outcome == FeedbackOutcome.NotFound)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else if (outcome == FeedbackOutcome.AlreadyReplied)
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = DonorMessages.FeedbackAlreadyReplied;
                }
                else
                {
                    result.StatusCode = ErrorCodes.InternalServerError;
                    result.StatusMessage = ErrorMessages.SaveFailed;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.FeedbackFailed, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
