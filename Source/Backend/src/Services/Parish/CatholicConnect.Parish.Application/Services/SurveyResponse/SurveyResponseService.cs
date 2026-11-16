namespace CatholicConnect.Parish.Application.Services.SurveyResponse
{
    /// <summary>
    /// Business-logic implementation of ISurveyResponseService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Survey Form, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures;
    ///   the parish and the person answering are the token's.
    /// </summary>
    public class SurveyResponseService(ISurveyResponseRepository repository, UserContextData userContext, ILogger<SurveyResponseService> logger): ISurveyResponseService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the open surveys of the parish with the caller's answered flag.
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey Form list.
        /// Request Flow: SurveyResponseController.GetOpenSurveys() -> SurveyResponseService.GetOpenSurveysAsync() -> ISurveyResponseRepository.GetOpenAsync().
        /// Validation Details: OpenSurveyQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; the procedure lists the active surveys with a live question.
        /// Repository Interaction: Calls ISurveyResponseRepository.GetOpenAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging and search values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetOpenSurveysAsync(OpenSurveyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetOpenAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetSurveyFormFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the form of one open survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey Form of one survey.
        /// Request Flow: SurveyResponseController.GetSurveyForm() -> SurveyResponseService.GetFormAsync() -> ISurveyResponseRepository.GetFormAsync().
        /// Validation Details: A non-positive id is not open without a database call; the request must carry a user.
        /// Business Logic: A survey that is not open (inactive, deleted, of another parish, without questions) is refused; an answered one is read with its
        /// answered flag (the page shows it read only).
        /// Repository Interaction: Calls ISurveyResponseRepository.GetFormAsync().
        /// Response Details: Success with the form; UnAuthorized; NotFound "This Survey Is Not Open For Answers."; InternalServerError (logged).
        /// </remarks>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>ResultArgs containing the form.</returns>
        public async Task<ResultArgs> GetFormAsync(int surveyId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var form = surveyId > 0 ? await repository.GetFormAsync(surveyId) : null;
                    result.ResultData = form;
                    (result.StatusCode, result.StatusMessage) = form is null ? (ErrorCodes.NotFound, ParishMessages.SurveyNotOpen) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetSurveyFormFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the caller's answers to one open survey.
        /// </summary>
        /// <remarks>
        /// Purpose: Send the Survey Form.
        /// Request Flow: SurveyResponseController.SaveSurveyResponse() -> SurveyResponseService.SaveAsync() -> ISurveyResponseRepository.SaveAsync().
        /// Validation Details: SurveyResponseDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapRefusal): the survey must be open, the caller answers it once, the answers must fit the questions and
        /// cover the required ones.
        /// Repository Interaction: Calls ISurveyResponseRepository.SaveAsync().
        /// Response Details: Created with "Saved Successfully." and the new response id; UnAuthorized; NotFound; Conflict; UnprocessableEntity;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The survey and the answers.</param>
        /// <returns>ResultArgs with the outcome and the new response identifier.</returns>
        public async Task<ResultArgs> SaveAsync(SurveyResponseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var saved = await repository.SaveAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : MapRefusal((SurveyResponseSaveStatus)saved.Result);
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveSurveyResponseFailed, userContext.UserId, input.SurveyId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of the save of Parish.usp_SurveyResponse_Manage to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(SurveyResponseSaveStatus status)
        {
            return status switch
            {
                SurveyResponseSaveStatus.NotOpen => (ErrorCodes.NotFound, ParishMessages.SurveyNotOpen),
                SurveyResponseSaveStatus.Answered => (ErrorCodes.Conflict, ParishMessages.SurveyAlreadyAnswered),
                SurveyResponseSaveStatus.AnswersMisfit => (ErrorCodes.UnprocessableEntity, ParishMessages.SurveyAnswersMisfit),
                SurveyResponseSaveStatus.RequiredMissing => (ErrorCodes.UnprocessableEntity, ParishMessages.SurveyRequiredMissing),
                SurveyResponseSaveStatus.NoAnswer => (ErrorCodes.UnprocessableEntity, ParishMessages.SurveyNoAnswer),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
