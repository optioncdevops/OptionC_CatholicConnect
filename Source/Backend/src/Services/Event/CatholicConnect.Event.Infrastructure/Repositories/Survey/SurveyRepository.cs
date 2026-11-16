namespace CatholicConnect.Event.Infrastructure.Repositories.Survey
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ISurveyRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_Survey_Manage (the survey engine shared with the Donor service) through IDapperHandler; the parish and the user come from UserContextData and are
    ///   never a value of the request; only Result DTOs leave this layer.
    /// </summary>
    public class SurveyRepository(IDapperHandler dapperHandler, UserContextData userContext): ISurveyRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the surveys of a tab.
        /// </summary>
        /// <remarks>
        /// Purpose: The Surveys page (Event Surveys and Default Surveys tabs).
        /// Request Flow: ISurveyService.GetSurveyListAsync() -> SurveyRepository.GetSurveyListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the tab, audience, event filter, search, sort and paging as given; the page and the total count are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of SurveyRowResult.
        /// </remarks>
        /// <param name="query">The tab, filters, paging, search and sort.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<SurveyRowResult>> GetSurveyListAsync(SurveyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Audience, query.Audience, DbType.Byte);
            parameters.Add(Params.Survey.EventScope, query.EventScope, DbType.Byte);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.SurveyManage, parameters, async grid => new PagedResult<SurveyRowResult>
            {
                Items = [.. await grid.ReadAsync<SurveyRowResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one survey with its questions and options and the events of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The survey builder (add: id 0 gives the blank form; edit).
        /// Request Flow: ISurveyService.GetSurveyByIdAsync() -> SurveyRepository.GetSurveyByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The four result sets (survey, questions, options, events) are read in one round trip and the options are placed under their questions; a survey
        /// of another parish or a deleted one has no row.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Four (by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A SurveyEditResult (the survey is null for id 0 or an unknown survey).
        /// </remarks>
        /// <param name="id">The survey identifier, or 0 for the blank form.</param>
        /// <returns>The survey form.</returns>
        public async Task<SurveyEditResult> GetSurveyByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var form = await dapperHandler.QueryMultipleAsync(StoredProcedure.SurveyManage, parameters, async grid =>
            {
                var survey = await grid.ReadFirstOrDefaultAsync<SurveyDetailResult>();
                var questions = (await grid.ReadAsync<SurveyQuestionResult>()).ToList();
                var options = (await grid.ReadAsync<SurveyOptionResult>()).ToLookup(option => option.QuestionId);
                foreach (var question in questions)
                {
                    question.Options = [.. options[question.Id]];
                }

                survey?.Questions = questions;
                return new SurveyEditResult { Survey = survey, Events = [.. await grid.ReadAsync<EventLookupResult>()] };
            }, CommandType.StoredProcedure);
            return form;
        }

        /// <summary>
        /// Reads the file name of the cover image of a survey of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff download of the survey image.
        /// Request Flow: ISurveyService.GetSurveyImageAsync() -> SurveyRepository.GetSurveyImageFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A survey of another parish, a deleted one or one without an image gives no file name.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Fourteen (image file name) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 with the file name, or 0.
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<SurveySaveResult> GetSurveyImageFileNameAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Fourteen, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<SurveySaveResult>(StoredProcedure.SurveyManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Reads the results of a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey Results page (the counts per question and option).
        /// Request Flow: ISurveyService.GetSurveyResultsAsync() -> SurveyRepository.GetSurveyResultsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The header, the questions and the options with their counts are read in one round trip and the options are placed under their questions; the event
        /// filter applies to a default survey only.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Ten (results) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A SurveyReportResult, or null when the survey is not of the parish.
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <param name="eventId">The event of a default survey, or null for every event.</param>
        /// <returns>The results, or null.</returns>
        public async Task<SurveyReportResult?> GetSurveyResultsAsync(int id, int? eventId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Ten, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            var report = await dapperHandler.QueryMultipleAsync(StoredProcedure.SurveyManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<SurveyReportResult>();
                var questions = (await grid.ReadAsync<SurveyReportQuestionResult>()).ToList();
                var options = (await grid.ReadAsync<SurveyReportOptionResult>()).ToLookup(option => option.QuestionId);
                foreach (var question in questions)
                {
                    question.Options = [.. options[question.Id]];
                }

                header?.Questions = questions;
                return header;
            }, CommandType.StoredProcedure);
            return report;
        }

        /// <summary>
        /// Reads one page of the text answers of a question.
        /// </summary>
        /// <remarks>
        /// Purpose: The text answers of the Survey Results page.
        /// Request Flow: ISurveyService.GetSurveyTextAnswersAsync() -> SurveyRepository.GetSurveyTextAnswersAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Newest first; the page and the total count are read in one round trip; a question that is not of the survey gives an empty page.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Eleven (text answers) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of SurveyTextAnswerResult.
        /// </remarks>
        /// <param name="query">The survey, question, event and paging.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<SurveyTextAnswerResult>> GetSurveyTextAnswersAsync(SurveyTextAnswerQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eleven, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Id, query.Id, DbType.Int32);
            parameters.Add(Params.Survey.QuestionId, query.QuestionId, DbType.Int32);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.SurveyManage, parameters, async grid => new PagedResult<SurveyTextAnswerResult>
            {
                Items = [.. await grid.ReadAsync<SurveyTextAnswerResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the respondents of a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The respondent list of the Survey Results page.
        /// Request Flow: ISurveyService.GetSurveyRespondentsAsync() -> SurveyRepository.GetSurveyRespondentsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the sort and paging as given; the page and the total count are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Twelve (respondents) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of SurveyRespondentResult.
        /// </remarks>
        /// <param name="query">The survey, event and paging.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<SurveyRespondentResult>> GetSurveyRespondentsAsync(SurveyRespondentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Twelve, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Id, query.Id, DbType.Int32);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.SurveyManage, parameters, async grid => new PagedResult<SurveyRespondentResult>
            {
                Items = [.. await grid.ReadAsync<SurveyRespondentResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the events of the parish with their evaluation counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The Event Evaluations list.
        /// Request Flow: IEvaluationService.GetEvaluationListAsync() -> SurveyRepository.GetEvaluationListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the search, sort and paging as given; the signed-in user is passed to find the user's own evaluation; the page and the count are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Thirteen (evaluations) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of EvaluationRowResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<EvaluationRowResult>> GetEvaluationListAsync(EvaluationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Thirteen, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.SurveyManage, parameters, async grid => new PagedResult<EvaluationRowResult>
            {
                Items = [.. await grid.ReadAsync<EvaluationRowResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the evaluation form of an event with the signed-in user's own answers.
        /// </summary>
        /// <remarks>
        /// Purpose: The evaluation form and, through its survey id, the evaluation results.
        /// Request Flow: IEvaluationService.GetEvaluationFormAsync() -> SurveyRepository.GetEvaluationFormAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: No survey id is sent: the procedure picks the newest Published staff survey of the event, else of the parish (decision P9-10); the respondent is the
        /// signed-in user (type 3). The four result sets are read in one round trip, the options are placed under their questions and the answer rows are grouped per question.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Nine (respondent form) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A SurveyFormResult, or null when there is no form.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The form, or null.</returns>
        public async Task<SurveyFormResult?> GetEvaluationFormAsync(int eventId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Audience, SurveyLimits.AudienceStaff, DbType.Byte);
            parameters.Add(Params.Evaluation.RespondentType, SurveyLimits.AudienceStaff, DbType.Byte);
            parameters.Add(Params.Evaluation.RespondentId, userContext.UserId, DbType.Int32);
            var form = await dapperHandler.QueryMultipleAsync(StoredProcedure.SurveyManage, parameters, async grid =>
            {
                var survey = await grid.ReadFirstOrDefaultAsync<SurveyDetailResult>();
                var questions = (await grid.ReadAsync<SurveyQuestionResult>()).ToList();
                var options = (await grid.ReadAsync<SurveyOptionResult>()).ToLookup(option => option.QuestionId);
                var rows = (await grid.ReadAsync<SurveyAnswerRowResult>()).ToList();
                foreach (var question in questions)
                {
                    question.Options = [.. options[question.Id]];
                }

                survey?.Questions = questions;
                return survey is null ? null : new SurveyFormResult
                {
                    Survey = survey,
                    Answers = [.. rows.GroupBy(row => row.QuestionId).Select(group => new SurveyAnswerResult { QuestionId = group.Key, OptionIds = [.. group.Select(row => row.OptionId).OfType<int>()], AnswerText = group.Select(row => row.AnswerText).FirstOrDefault(text => text is not null) })]
                };
            }, CommandType.StoredProcedure);
            return form;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts a survey with its questions and options.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form of the survey builder.
        /// Request Flow: ISurveyService.AddSurveyAsync() -> SurveyRepository.AddSurveyAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The questions are serialised to one JSON document (CommonMethods.SerializeObject, PascalCase names) in the order shown; the procedure checks the
        /// title, the event, the structure and the 200-survey limit and writes everything in one transaction; the creator is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new id, or a SurveySaveStatus.
        /// </remarks>
        /// <param name="input">The survey.</param>
        /// <returns>The outcome row.</returns>
        public async Task<SurveySaveResult> AddSurveyAsync(SurveyDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, input.EventId, DbType.Int32);
            parameters.Add(Params.Common.Audience, input.Audience, DbType.Byte);
            parameters.Add(Params.Common.Title, input.Title, DbType.String, size: SurveyLimits.TitleMaxLength);
            parameters.Add(Params.Common.Status, input.Status, DbType.Byte);
            parameters.Add(Params.Common.Questions, CommonMethods.SerializeObject(input.Questions), DbType.String, size: -1);
            var outcome = await dapperHandler.QuerySingleAsync<SurveySaveResult>(StoredProcedure.SurveyManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Sets or clears the cover image of a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The image upload and the image remove of the survey builder.
        /// Request Flow: ISurveyService.UploadSurveyImageAsync() / DeleteSurveyImageAsync() -> SurveyRepository.SetSurveyImageAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: A file name sets the image, null removes it; the previous file name comes back so the service can remove the file; the updater is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Seven (set image) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 with the previous file name, or 0.
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <param name="fileName">The server-chosen file name, or null to clear the image.</param>
        /// <returns>The outcome row.</returns>
        public async Task<SurveySaveResult> SetSurveyImageAsync(int id, string? fileName)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.FileName, fileName, DbType.String, size: EventLimits.StoredFileNameMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<SurveySaveResult>(StoredProcedure.SurveyManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Saves the signed-in user's evaluation of an event (insert, or update of the user's own earlier answers).
        /// </summary>
        /// <remarks>
        /// Purpose: Save the evaluation form.
        /// Request Flow: IEvaluationService.SaveEvaluationAsync() -> SurveyRepository.SaveEvaluationAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The answers are serialised to one JSON array (PascalCase names); the respondent is the signed-in user (type 3), whose name and e-mail the procedure
        /// reads from dbo.UserDetails; the procedure checks the survey, the questions and the options and replaces the user's earlier answers.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Eight (save response) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the response id with IsUpdate, or a SurveySaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The survey and the answers.</param>
        /// <returns>The outcome row.</returns>
        public async Task<SurveyResponseSaveResult> SaveEvaluationAsync(int eventId, EvaluationAnswersDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.SurveyId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Audience, SurveyLimits.AudienceStaff, DbType.Byte);
            parameters.Add(Params.Evaluation.RespondentType, SurveyLimits.AudienceStaff, DbType.Byte);
            parameters.Add(Params.Evaluation.RespondentId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Answers, CommonMethods.SerializeObject(input.Answers), DbType.String, size: -1);
            var outcome = await dapperHandler.QuerySingleAsync<SurveyResponseSaveResult>(StoredProcedure.SurveyManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a survey with its questions and options.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form of the survey builder.
        /// Request Flow: ISurveyService.UpdateSurveyAsync() -> SurveyRepository.UpdateSurveyAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The whole survey is sent as one JSON document; the procedure merges the questions and options by id, refuses a structure change once a response
        /// exists and writes in one transaction; the updater is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a SurveySaveStatus.
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <param name="input">The survey.</param>
        /// <returns>The outcome row.</returns>
        public async Task<SurveySaveResult> UpdateSurveyAsync(int id, SurveyDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.EventId, input.EventId, DbType.Int32);
            parameters.Add(Params.Common.Audience, input.Audience, DbType.Byte);
            parameters.Add(Params.Common.Title, input.Title, DbType.String, size: SurveyLimits.TitleMaxLength);
            parameters.Add(Params.Common.Status, input.Status, DbType.Byte);
            parameters.Add(Params.Common.Questions, CommonMethods.SerializeObject(input.Questions), DbType.String, size: -1);
            var outcome = await dapperHandler.QuerySingleAsync<SurveySaveResult>(StoredProcedure.SurveyManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Sets the status of a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The Draft, Published and Closed actions of the survey list.
        /// Request Flow: ISurveyService.SetSurveyStatusAsync() -> SurveyRepository.SetSurveyStatusAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the status was validated before the action ran.
        /// Business Logic: A survey of another parish or a deleted one is not found; the updater is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Six (set status) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or 0.
        /// </remarks>
        /// <param name="input">The survey and the new status.</param>
        /// <returns>The outcome row.</returns>
        public async Task<SurveySaveResult> SetSurveyStatusAsync(SurveyStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Status, input.Status, DbType.Byte);
            var outcome = await dapperHandler.QuerySingleAsync<SurveySaveResult>(StoredProcedure.SurveyManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a survey (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a survey.
        /// Request Flow: ISurveyService.DeleteSurveyAsync() -> SurveyRepository.DeleteSurveyAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The row is flagged deleted by the signed-in user; the responses and the image file stay (decision P9-5).
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or 0.
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<SurveySaveResult> DeleteSurveyAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<SurveySaveResult>(StoredProcedure.SurveyManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
