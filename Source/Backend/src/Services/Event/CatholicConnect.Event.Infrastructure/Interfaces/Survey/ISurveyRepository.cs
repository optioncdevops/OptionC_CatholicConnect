namespace CatholicConnect.Event.Infrastructure.Interfaces.Survey
{
    /// <summary>
    /// Repository interface of the survey engine (dbo.usp_Survey_Manage, shared with the Donor service) for the Event microservice: the surveys of the parish, their
    /// results and the staff evaluation of an event.
    /// Repository Responsibility:
    /// - Declares the procedure calls used by SurveyService and EvaluationService; the parish and the user are the signed-in user's (UserContextData).
    /// </summary>
    public interface ISurveyRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the surveys of a tab.
        /// </summary>
        /// <remarks>
        /// Purpose: The Surveys page (Event Surveys and Default Surveys tabs).
        /// Request Flow: ISurveyService.GetSurveyListAsync() -> ISurveyRepository.GetSurveyListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The tab, audience, event filter, search, sort and paging are applied in SQL; the page and the total count come back in one round trip.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of SurveyRowResult.
        /// </remarks>
        /// <param name="query">The tab, filters, paging, search and sort.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<SurveyRowResult>> GetSurveyListAsync(SurveyQueryDTO query);

        /// <summary>
        /// Reads one survey with its questions and options and the events of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The survey builder (add: id 0 gives the blank form; edit).
        /// Request Flow: ISurveyService.GetSurveyByIdAsync() -> ISurveyRepository.GetSurveyByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A survey of another parish or a deleted one has no row.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Four (by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A SurveyEditResult (the survey is null for id 0 or an unknown survey).
        /// </remarks>
        /// <param name="id">The survey identifier, or 0 for the blank form.</param>
        /// <returns>The survey form.</returns>
        Task<SurveyEditResult> GetSurveyByIdAsync(int id);

        /// <summary>
        /// Reads the file name of the cover image of a survey of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff download of the survey image.
        /// Request Flow: ISurveyService.GetSurveyImageAsync() -> ISurveyRepository.GetSurveyImageFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A survey of another parish, a deleted one or one without an image gives no file name.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Fourteen (image file name) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 with the file name, or 0.
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<SurveySaveResult> GetSurveyImageFileNameAsync(int id);

        /// <summary>
        /// Reads the results of a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey Results page (the counts per question and option).
        /// Request Flow: ISurveyService.GetSurveyResultsAsync() -> ISurveyRepository.GetSurveyResultsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The event filter applies to a default survey only; an event survey has the responses of its own event.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Ten (results) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A SurveyReportResult, or null when the survey is not of the parish.
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <param name="eventId">The event of a default survey, or null for every event.</param>
        /// <returns>The results, or null.</returns>
        Task<SurveyReportResult?> GetSurveyResultsAsync(int id, int? eventId);

        /// <summary>
        /// Reads one page of the text answers of a question.
        /// </summary>
        /// <remarks>
        /// Purpose: The text answers of the Survey Results page.
        /// Request Flow: ISurveyService.GetSurveyTextAnswersAsync() -> ISurveyRepository.GetSurveyTextAnswersAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Newest first; a question that is not of the survey, or a survey of another parish, gives an empty page.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Eleven (text answers) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of SurveyTextAnswerResult.
        /// </remarks>
        /// <param name="query">The survey, question, event and paging.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<SurveyTextAnswerResult>> GetSurveyTextAnswersAsync(SurveyTextAnswerQueryDTO query);

        /// <summary>
        /// Reads one page of the respondents of a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The respondent list of the Survey Results page.
        /// Request Flow: ISurveyService.GetSurveyRespondentsAsync() -> ISurveyRepository.GetSurveyRespondentsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Sorted by submitted time (default, newest first) or name; a survey of another parish gives an empty page.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Twelve (respondents) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of SurveyRespondentResult.
        /// </remarks>
        /// <param name="query">The survey, event and paging.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<SurveyRespondentResult>> GetSurveyRespondentsAsync(SurveyRespondentQueryDTO query);

        /// <summary>
        /// Reads one page of the events of the parish with their evaluation counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The Event Evaluations list.
        /// Request Flow: IEvaluationService.GetEvaluationListAsync() -> ISurveyRepository.GetEvaluationListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Counts the staff responses of each event and finds the signed-in user's own.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Thirteen (evaluations) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of EvaluationRowResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<EvaluationRowResult>> GetEvaluationListAsync(EvaluationQueryDTO query);

        /// <summary>
        /// Reads the evaluation form of an event with the signed-in user's own answers.
        /// </summary>
        /// <remarks>
        /// Purpose: The evaluation form and, through its survey id, the evaluation results.
        /// Request Flow: IEvaluationService.GetEvaluationFormAsync() -> ISurveyRepository.GetEvaluationFormAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The form is the newest Published staff survey of the event, else of the parish; once the user has answered it stays readable.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Nine (respondent form), audience 3, respondent type 3, through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A SurveyFormResult, or null when there is no form.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The form, or null.</returns>
        Task<SurveyFormResult?> GetEvaluationFormAsync(int eventId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts a survey with its questions and options.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form of the survey builder.
        /// Request Flow: ISurveyService.AddSurveyAsync() -> ISurveyRepository.AddSurveyAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The questions are serialised to one JSON document (CommonMethods.SerializeObject, PascalCase names) in the order shown; the procedure checks the
        /// title, the event, the structure and the 200-survey limit and writes everything in one transaction; the creator is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new id, or a SurveySaveStatus.
        /// </remarks>
        /// <param name="input">The survey.</param>
        /// <returns>The outcome row.</returns>
        Task<SurveySaveResult> AddSurveyAsync(SurveyDTO input);

        /// <summary>
        /// Sets or clears the cover image of a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The image upload and the image remove of the survey builder.
        /// Request Flow: ISurveyService.UploadSurveyImageAsync() / DeleteSurveyImageAsync() -> ISurveyRepository.SetSurveyImageAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: A file name sets the image, null removes it; the previous file name comes back so the service can remove the file.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Seven (set image) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 with the previous file name, or 0.
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <param name="fileName">The server-chosen file name, or null to clear the image.</param>
        /// <returns>The outcome row.</returns>
        Task<SurveySaveResult> SetSurveyImageAsync(int id, string? fileName);

        /// <summary>
        /// Saves the signed-in user's evaluation of an event (insert, or update of the user's own earlier answers).
        /// </summary>
        /// <remarks>
        /// Purpose: Save the evaluation form.
        /// Request Flow: IEvaluationService.SaveEvaluationAsync() -> ISurveyRepository.SaveEvaluationAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The answers are serialised to one JSON array; the respondent is the signed-in user (type 3), whose name and e-mail the procedure reads from dbo.UserDetails.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Eight (save response), audience 3, through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the response id with IsUpdate, or a SurveySaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The survey and the answers.</param>
        /// <returns>The outcome row.</returns>
        Task<SurveyResponseSaveResult> SaveEvaluationAsync(int eventId, EvaluationAnswersDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a survey with its questions and options.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form of the survey builder.
        /// Request Flow: ISurveyService.UpdateSurveyAsync() -> ISurveyRepository.UpdateSurveyAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The whole survey is sent; the procedure merges the questions and options by id, refuses a structure change once a response exists and writes in one transaction; the updater is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a SurveySaveStatus.
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <param name="input">The survey.</param>
        /// <returns>The outcome row.</returns>
        Task<SurveySaveResult> UpdateSurveyAsync(int id, SurveyDTO input);

        /// <summary>
        /// Sets the status of a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The Draft, Published and Closed actions of the survey list.
        /// Request Flow: ISurveyService.SetSurveyStatusAsync() -> ISurveyRepository.SetSurveyStatusAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the status was validated before the action ran.
        /// Business Logic: A survey of another parish or a deleted one is not found; the updater is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Six (set status) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or 0.
        /// </remarks>
        /// <param name="input">The survey and the new status.</param>
        /// <returns>The outcome row.</returns>
        Task<SurveySaveResult> SetSurveyStatusAsync(SurveyStatusDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a survey (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a survey.
        /// Request Flow: ISurveyService.DeleteSurveyAsync() -> ISurveyRepository.DeleteSurveyAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The row is flagged deleted; the responses and the image file stay.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or 0.
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<SurveySaveResult> DeleteSurveyAsync(int id);

        #endregion DELETE Methods
    }
}
