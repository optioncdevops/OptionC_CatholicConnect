namespace CatholicConnect.Event.Application.Contracts.Evaluation
{
    /// <summary>
    /// Service contract of the Event Evaluations page of the Event microservice (feature Event Evaluations): the post-event evaluation of the staff, built on the survey
    /// engine as a survey of the audience Staff Evaluation (decision P9-10).
    /// Service Responsibility:
    /// - Declares the ResultArgs operations of the evaluation pages; the parish and the user are the signed-in user's, never a value of the request.
    /// </summary>
    public interface IEvaluationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the events of the parish with their evaluation counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The Event Evaluations list.
        /// Request Flow: EvaluationController.GetEvaluations() -> IEvaluationService.GetEvaluationListAsync() -> ISurveyRepository.GetEvaluationListAsync().
        /// Validation Details: EvaluationQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the search, sort and paging as given.
        /// Repository Interaction: Calls ISurveyRepository.GetEvaluationListAsync().
        /// Response Details: Success with a PagedResult of EvaluationRowResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetEvaluationListAsync(EvaluationQueryDTO query);

        /// <summary>
        /// Returns the results of the evaluation of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The results of the Event Evaluations page.
        /// Request Flow: EvaluationController.GetEventEvaluation() -> IEvaluationService.GetEventEvaluationAsync() -> ISurveyRepository.GetEvaluationFormAsync(), GetSurveyResultsAsync() and GetSurveyRespondentsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The form of the event is found as for the evaluation form; its results and the staff who answered (at most 100, newest first) are read for the event.
        /// No form answers NotFound with "No Evaluation Form Is Published For This Parish.".
        /// Repository Interaction: Calls ISurveyRepository.GetEvaluationFormAsync(), GetSurveyResultsAsync() and GetSurveyRespondentsAsync().
        /// Response Details: Success with an EvaluationReportResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the results.</returns>
        Task<ResultArgs> GetEventEvaluationAsync(int eventId);

        /// <summary>
        /// Returns the evaluation form of an event with the signed-in user's own answers.
        /// </summary>
        /// <remarks>
        /// Purpose: The evaluation form of the Event Evaluations page.
        /// Request Flow: EvaluationController.GetEvaluationForm() -> IEvaluationService.GetEvaluationFormAsync() -> ISurveyRepository.GetEvaluationFormAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The form is the newest Published staff survey of the event, else of the parish; no form answers NotFound with
        /// "No Evaluation Form Is Published For This Parish.".
        /// Repository Interaction: Calls ISurveyRepository.GetEvaluationFormAsync().
        /// Response Details: Success with an EvaluationFormResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the form.</returns>
        Task<ResultArgs> GetEvaluationFormAsync(int eventId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the signed-in user's evaluation of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the evaluation form (the first save, or an update of the user's own answers).
        /// Request Flow: EvaluationController.SaveEvaluation() -> IEvaluationService.SaveEvaluationAsync() -> ISurveyRepository.SaveEvaluationAsync().
        /// Validation Details: EvaluationAnswersDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Saved Successfully." (first save) or "Updated Successfully.", NotFound, Conflict for a survey that is not
        /// Published, UnprocessableEntity for a required question left unanswered or an answer that is not one of the options.
        /// Repository Interaction: Calls ISurveyRepository.SaveEvaluationAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The survey and the answers.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveEvaluationAsync(int eventId, EvaluationAnswersDTO input);

        #endregion POST Methods
    }
}
