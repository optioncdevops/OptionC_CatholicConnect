namespace CatholicConnect.Donor.Application.Services.SurveyAnswer
{
    /// <summary>
    /// Business-logic implementation of ISurveyAnswerService for the Donor microservice (PHASE.md 1.1 "Which survey an event offers",
    /// "Answering (G5)", "Donor Survey page"; D-B.16).
    /// Service Responsibility:
    /// - Reads the survey offered for an event and the donor's answers, and saves his answers by option id, through ISurveyAnswerRepository (the
    ///   donor is the token's, in the repository); maps the procedure outcomes to explicit statuses and catalogue messages.
    /// </summary>
    public class SurveyAnswerService(ISurveyAnswerRepository repository, UserContextData userContext, ILogger<SurveyAnswerService> logger): ISurveyAnswerService
    {
        #region GET Methods

        /// <summary>
        /// Returns the survey offered to the caller for an event, or no data when nothing is offered.
        /// </summary>
        /// <remarks>
        /// Purpose: The post-donation survey dialog of Make Donation (legacy fetch-admin-survey with UserId: no organisation, licence, membership
        /// or answered check, defects 1 and 8).
        /// Request Flow: SurveyAnswerController.GetForEvent() -> SurveyAnswerService.GetForEventAsync() -> ISurveyAnswerRepository.GetForEventAsync().
        /// Validation Details: SurveyEventDTOValidator ran before the action.
        /// Business Logic: No offer (the event is not visible to the caller) -> NotFound "No Record Found."; a visible event -> Success with the
        /// survey, or with no data when nothing is offered (the kind of the event's switch disabled for the organisation, no live survey or
        /// question, or answered already).
        /// Repository Interaction: Calls ISurveyAnswerRepository.GetForEventAsync() (Donor.usp_SurveyAnswer_Manage ActionId 1).
        /// Response Details: Success "Data Retrieved Successfully." with the SurveyToAnswerResult or null; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The event.</param>
        /// <returns>ResultArgs with the survey.</returns>
        public async Task<ResultArgs> GetForEventAsync(SurveyEventDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var result = new ResultArgs();
            try
            {
                var offer = await repository.GetForEventAsync(key);
                result.ResultData = offer?.Survey;
                result.StatusCode = offer is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                result.StatusMessage = offer is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SurveyAnswerFailed, 0, key.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the surveys the caller answered.
        /// </summary>
        /// <remarks>
        /// Purpose: The donor's Survey page (legacy fetch-donor-survey: the donor from the browser, the whole list, defect 1).
        /// Request Flow: SurveyAnswerController.GetMine() -> SurveyAnswerService.GetMineAsync() -> ISurveyAnswerRepository.GetMineAsync().
        /// Validation Details: SurveyQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given; an empty page is a success.
        /// Repository Interaction: Calls ISurveyAnswerRepository.GetMineAsync() (Donor.usp_SurveyAnswer_Manage ActionId 3).
        /// Response Details: Success "Data Retrieved Successfully." with the PagedResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetMineAsync(SurveyQueryDTO query)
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
                AppLogger.LogError(logger, ex, DonorLogMessages.SurveyAnswerFailed, 0, 0, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the caller's answers of one survey and event.
        /// </summary>
        /// <remarks>
        /// Purpose: The read-only view (legacy fetch-donor-view-survey: the donor from the browser).
        /// Request Flow: SurveyAnswerController.GetMyAnswers() -> SurveyAnswerService.GetMyAnswersAsync() -> ISurveyAnswerRepository.GetMyAnswersAsync().
        /// Validation Details: SurveyAnswerKeyDTOValidator ran before the action.
        /// Business Logic: No answer of the caller for the survey and event -> NotFound "No Record Found.".
        /// Repository Interaction: Calls ISurveyAnswerRepository.GetMyAnswersAsync() (Donor.usp_SurveyAnswer_Manage ActionId 4).
        /// Response Details: Success "Data Retrieved Successfully." with the SurveyToAnswerResult; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The survey and the event.</param>
        /// <returns>ResultArgs with the survey.</returns>
        public async Task<ResultArgs> GetMyAnswersAsync(SurveyAnswerKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var result = new ResultArgs();
            try
            {
                var survey = await repository.GetMyAnswersAsync(key);
                result.ResultData = survey;
                result.StatusCode = survey is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                result.StatusMessage = survey is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SurveyAnswerFailed, key.SurveyId, key.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the caller's answers.
        /// </summary>
        /// <remarks>
        /// Purpose: Submit (legacy save-donor-survey: "Saved Successfully." / "Unable to save.", no check, duplicates on every donation, defect 8).
        /// Request Flow: SurveyAnswerController.Save() -> SurveyAnswerService.SaveAsync() -> ISurveyAnswerRepository.SaveAsync().
        /// Validation Details: SurveyAnswerSaveDTOValidator ran before the action (at least one answer, each question once, text at most 100,
        /// distinct options).
        /// Business Logic: Outcome Done -> Created "Saved Successfully."; NotFound (not the survey offered for the event nor shared with the
        /// caller, or a question or option not of the survey) -> NotFound "No Record Found."; AlreadyAnswered -> Conflict "You Have Already
        /// Answered This Survey."; SingleChoiceMany -> UnprocessableEntity "Select One Option."; AnswerMismatch -> UnprocessableEntity "The
        /// Answers Do Not Match The Questions."; any other code -> InternalServerError "Failed To Save Record.".
        /// Repository Interaction: Calls ISurveyAnswerRepository.SaveAsync() (Donor.usp_SurveyAnswer_Manage ActionId 2).
        /// Response Details: ResultArgs without data.
        /// </remarks>
        /// <param name="input">The survey, the event and the answers.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveAsync(SurveyAnswerSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var outcome = (SurveyOutcome)(await repository.SaveAsync(input)).Outcome;
                if (outcome == SurveyOutcome.Done)
                {
                    result.StatusCode = ErrorCodes.Created;
                    result.StatusMessage = ErrorMessages.SavedSuccessfully;
                }
                else if (outcome == SurveyOutcome.NotFound)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else if (outcome == SurveyOutcome.AlreadyAnswered)
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = DonorMessages.SurveyAlreadyAnswered;
                }
                else if (outcome is SurveyOutcome.SingleChoiceMany or SurveyOutcome.AnswerMismatch)
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = outcome == SurveyOutcome.SingleChoiceMany ? DonorMessages.SurveySingleOption : DonorMessages.SurveyAnswerMismatch;
                }
                else
                {
                    result.StatusCode = ErrorCodes.InternalServerError;
                    result.StatusMessage = ErrorMessages.SaveFailed;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SurveyAnswerFailed, input.SurveyId, input.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
