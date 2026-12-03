namespace CatholicConnect.Event.Application.Services.Evaluation
{
    /// <summary>
    /// Business-logic implementation of IEvaluationService for the Event microservice (decision P9-10): the post-event evaluation of the staff, built on the survey engine as
    /// a survey of the audience Staff Evaluation.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Event Evaluations page, maps the typed procedure outcomes (SurveySaveStatus) to catalog messages and explicit status codes
    ///   and logs failures; the parish and the user are the ones of the token (in the repository).
    /// </summary>
    public class EvaluationService(ISurveyRepository repository, UserContextData userContext, ILogger<EvaluationService> logger): IEvaluationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the events of the parish with their evaluation counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The Event Evaluations list.
        /// Request Flow: EvaluationController.GetEvaluations() -> EvaluationService.GetEvaluationListAsync() -> ISurveyRepository.GetEvaluationListAsync().
        /// Validation Details: EvaluationQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the search, sort and paging as given.
        /// Repository Interaction: Calls ISurveyRepository.GetEvaluationListAsync().
        /// Response Details: Success with "Data retrieved successfully." and a PagedResult of EvaluationRowResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetEvaluationListAsync(EvaluationQueryDTO query)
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
                    result.ResultData = await repository.GetEvaluationListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetEvaluationsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the results of the evaluation of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The results of the Event Evaluations page.
        /// Request Flow: EvaluationController.GetEventEvaluation() -> EvaluationService.GetEventEvaluationAsync() -> ISurveyRepository.GetEvaluationFormAsync(), GetSurveyResultsAsync() and GetSurveyRespondentsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The form of the event is found as for the evaluation form; its results and the staff who answered (at most 100, newest first) are read for the event.
        /// No form answers NotFound with "No Evaluation Form Is Published For This Parish.".
        /// Repository Interaction: Calls ISurveyRepository.GetEvaluationFormAsync(), GetSurveyResultsAsync() and GetSurveyRespondentsAsync().
        /// Response Details: Success with "Data retrieved successfully." and an EvaluationReportResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the results.</returns>
        public async Task<ResultArgs> GetEventEvaluationAsync(int eventId)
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
                    var form = await repository.GetEvaluationFormAsync(eventId);
                    var report = form is null ? null : await repository.GetSurveyResultsAsync(form.Survey.Id, eventId);
                    if (form is null || report is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = EventMessages.SurveyNoEvaluationForm;
                    }
                    else
                    {
                        var respondents = await repository.GetSurveyRespondentsAsync(new SurveyRespondentQueryDTO { Id = form.Survey.Id, EventId = eventId, PageNumber = Constant.Paging.DefaultPageNumber, PageSize = Constant.Paging.MaxPageSize });
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = new EvaluationReportResult
                        {
                            SurveyId = report.SurveyId,
                            Title = report.Title,
                            EventId = report.EventId,
                            ResponseCount = report.ResponseCount,
                            Questions = report.Questions,
                            Respondents = [.. respondents.Items.Select(respondent => new EvaluationRespondentResult { Name = respondent.Name, SubmittedAt = respondent.SubmittedAt })]
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetEventEvaluationFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the evaluation form of an event with the signed-in user's own answers.
        /// </summary>
        /// <remarks>
        /// Purpose: The evaluation form of the Event Evaluations page.
        /// Request Flow: EvaluationController.GetEvaluationForm() -> EvaluationService.GetEvaluationFormAsync() -> ISurveyRepository.GetEvaluationFormAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The form is the newest Published staff survey of the event, else of the parish; no form answers NotFound with
        /// "No Evaluation Form Is Published For This Parish.".
        /// Repository Interaction: Calls ISurveyRepository.GetEvaluationFormAsync().
        /// Response Details: Success with "Data retrieved successfully." and an EvaluationFormResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the form.</returns>
        public async Task<ResultArgs> GetEvaluationFormAsync(int eventId)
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
                    var form = await repository.GetEvaluationFormAsync(eventId);
                    result.StatusCode = form is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = form is null ? EventMessages.SurveyNoEvaluationForm : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = form is null ? null : new EvaluationFormResult { EventName = form.Survey.EventName ?? string.Empty, Survey = form.Survey, Answers = form.Answers };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetEvaluationFormFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the signed-in user's evaluation of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the evaluation form (the first save, or an update of the user's own answers).
        /// Request Flow: EvaluationController.SaveEvaluation() -> EvaluationService.SaveEvaluationAsync() -> ISurveyRepository.SaveEvaluationAsync().
        /// Validation Details: EvaluationAnswersDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Saved successfully." (first save) or "Updated successfully.", NotFound, Conflict for a survey that is not
        /// Published, UnprocessableEntity for a required question left unanswered or an answer that is not one of the options.
        /// Repository Interaction: Calls ISurveyRepository.SaveEvaluationAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The survey and the answers.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveEvaluationAsync(int eventId, EvaluationAnswersDTO input)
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
                    var saved = await repository.SaveEvaluationAsync(eventId, input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Success, saved.IsUpdate ? ErrorMessages.UpdatedSuccessfully : ErrorMessages.SavedSuccessfully) : (SurveySaveStatus)saved.Result switch
                    {
                        SurveySaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        SurveySaveStatus.NotPublished => (ErrorCodes.Conflict, EventMessages.SurveyNotOpen),
                        SurveySaveStatus.RequiredUnanswered => (ErrorCodes.UnprocessableEntity, EventMessages.SurveyRequiredUnanswered),
                        SurveySaveStatus.InvalidReference => (ErrorCodes.UnprocessableEntity, EventMessages.SurveyAnswerNotAllowed),
                        SurveySaveStatus.Done or SurveySaveStatus.Exists or SurveySaveStatus.NoRecipient or SurveySaveStatus.Limit or SurveySaveStatus.Locked => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SaveEvaluationFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
