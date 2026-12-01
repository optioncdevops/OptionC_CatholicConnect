namespace CatholicConnect.Donor.Infrastructure.Repositories.Survey
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ISurveyRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_Survey_Manage through IDapperHandler with the names of Params. Every call passes @UserId, @OrgId and @RoleId of
    ///   UserContextData (legacy defect 1: the organisation, the creator and the default flag came from the browser); the questions and options
    ///   of a save travel as typed lists (Donor.SurveyQuestionList, Donor.SurveyOptionList; the legacy built XML and pipe-joined strings).
    /// </summary>
    public class SurveyRepository(IDapperHandler dapperHandler, UserContextData userContext): ISurveyRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the organisation's live event surveys.
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey tab of Survey Details (legacy fetch-survey-details table 0, the whole list with the organisation from the browser).
        /// Request Flow: SurveyService -> SurveyRepository.GetListAsync() -> Donor.usp_Survey_Manage.
        /// Validation Details: None; SurveyQueryDTOValidator ran before the action.
        /// Business Logic: Passes the token scope, the search, paging and sort; result set 1 the page, 2 the count.
        /// Repository Interaction: Donor.usp_Survey_Manage ActionId 5 (DefaultNumber.Five) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of SurveyListResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<SurveyListResult>> GetListAsync(SurveyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.SurveyManage, parameters, async grid => new PagedResult<SurveyListResult> { Items = [.. await grid.ReadAsync<SurveyListResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns the events an Admin may create a survey for.
        /// </summary>
        /// <remarks>
        /// Purpose: The Events select of Create Survey (legacy fetch-admin-survey table 1 with the wrong status codes, defect 12).
        /// Request Flow: SurveyService -> SurveyRepository.GetEventPickerAsync() -> Donor.usp_Survey_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the token scope.
        /// Repository Interaction: Donor.usp_Survey_Manage ActionId 6 (DefaultNumber.Six).
        /// Response Details: The events.
        /// </remarks>
        /// <returns>The events.</returns>
        public async Task<List<SurveyEventResult>> GetEventPickerAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<SurveyEventResult>(StoredProcedure.SurveyManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        /// <summary>
        /// Returns one page of the organisation's events with answers to the default survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The Default Survey tab (legacy fetch-survey-details table 1).
        /// Request Flow: SurveyService -> SurveyRepository.GetDefaultSurveyEventsAsync() -> Donor.usp_Survey_Manage.
        /// Validation Details: None; SurveyQueryDTOValidator ran before the action.
        /// Business Logic: Passes the token scope, the search, paging and sort; result set 1 the page, 2 the count.
        /// Repository Interaction: Donor.usp_Survey_Manage ActionId 8 (DefaultNumber.Eight) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of DefaultSurveyEventResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<DefaultSurveyEventResult>> GetDefaultSurveyEventsAsync(SurveyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.SurveyManage, parameters, async grid => new PagedResult<DefaultSurveyEventResult> { Items = [.. await grid.ReadAsync<DefaultSurveyEventResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns the id of the organisation's own default survey (0 when none exists).
        /// </summary>
        /// <remarks>
        /// Purpose: The Default Survey editor of the Admin (legacy: the editor merged the questions of every default survey, defect 14; one
        /// default survey per organisation since script 070).
        /// Request Flow: SurveyService -> SurveyRepository.GetDefaultAsync() -> Donor.usp_Survey_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the token's organisation and role (the procedure answers 0 for any role but the Admin).
        /// Repository Interaction: Donor.usp_Survey_Manage ActionId 7 (DefaultNumber.Seven).
        /// Response Details: The id row.
        /// </remarks>
        /// <returns>The id row.</returns>
        public async Task<DefaultSurveyResult> GetDefaultAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            var row = await dapperHandler.QuerySingleAsync<DefaultSurveyResult>(StoredProcedure.SurveyManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Returns a survey of the caller with its live questions and options, or null.
        /// </summary>
        /// <remarks>
        /// Purpose: The editor (legacy fetch-admin-survey ActionId 0, the survey from the browser without a scope check).
        /// Request Flow: SurveyService -> SurveyRepository.GetByIdAsync() -> Donor.usp_Survey_Manage.
        /// Validation Details: None; SurveyKeyDTOValidator ran before the action.
        /// Business Logic: Result set 1 the header (no row out of scope), 2 the questions, 3 the options, joined here by question.
        /// Repository Interaction: Donor.usp_Survey_Manage ActionId 4 (DefaultNumber.Four) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The survey, or null.
        /// </remarks>
        /// <param name="key">The survey.</param>
        /// <returns>The survey, or null.</returns>
        public async Task<SurveyDetailResult?> GetByIdAsync(SurveyKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.SurveyId, key.SurveyId, DbType.Int32);
            var survey = await dapperHandler.QueryMultipleAsync(StoredProcedure.SurveyManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<SurveyDetailResult>();
                var questions = (await grid.ReadAsync<SurveyEditorQuestionResult>()).ToList();
                var options = (await grid.ReadAsync<SurveyEditorOptionResult>()).ToList();
                foreach (var question in questions)
                {
                    question.Options = [.. options.Where(option => option.QuestionId == question.QuestionId)];
                }

                header?.Questions = questions;
                return header;
            }, CommandType.StoredProcedure);
            return survey;
        }

        /// <summary>
        /// Returns the stored image name of a survey the caller may see, or null.
        /// </summary>
        /// <remarks>
        /// Purpose: Survey/GetImage (legacy pages loaded the file from a public folder, from the viewer's organisation folder for a donor,
        /// defects 3 and 22).
        /// Request Flow: SurveyService -> SurveyRepository.GetImageFileNameAsync() -> Donor.usp_Survey_Manage.
        /// Validation Details: None; SurveyKeyDTOValidator ran before the action.
        /// Business Logic: Passes the caller, his organisation and role.
        /// Repository Interaction: Donor.usp_Survey_Manage ActionId 10 (DefaultNumber.Ten).
        /// Response Details: The name, or null.
        /// </remarks>
        /// <param name="key">The survey.</param>
        /// <returns>The name, or null.</returns>
        public async Task<StoredFileResult?> GetImageFileNameAsync(SurveyKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Ten, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.SurveyId, key.SurveyId, DbType.Int32);
            var stored = await dapperHandler.QueryFirstOrDefaultAsync<StoredFileResult>(StoredProcedure.SurveyManage, parameters, CommandType.StoredProcedure);
            return stored;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a survey with its questions and options.
        /// </summary>
        /// <remarks>
        /// Purpose: Create Survey and the first save of the Default Survey (legacy save-admin-survey: no transaction, @@IDENTITY, defect 10).
        /// Request Flow: SurveyService -> SurveyRepository.CreateAsync() -> Donor.usp_Survey_Manage.
        /// Validation Details: None; SurveyCreateDTOValidator ran before the action.
        /// Business Logic: The questions numbered 1.. in the order given (their sort order), the options numbered 1.. per question; the procedure
        /// checks the event, the title and the default survey and saves in one transaction.
        /// Repository Interaction: Donor.usp_Survey_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The outcome row (Outcome, SurveyId).
        /// </remarks>
        /// <param name="input">The survey.</param>
        /// <returns>The outcome row.</returns>
        public async Task<SurveySaveResult> CreateAsync(SurveyCreateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var questions = new DataTable();
            questions.Columns.Add("RowNo", typeof(int));
            questions.Columns.Add(nameof(SurveyQuestionInputDTO.QuestionId), typeof(int));
            questions.Columns.Add(nameof(SurveyQuestionInputDTO.QuestionText), typeof(string));
            questions.Columns.Add(nameof(SurveyQuestionInputDTO.QuestionType), typeof(byte));
            questions.Columns.Add("SortOrder", typeof(int));
            using var options = new DataTable();
            options.Columns.Add("RowNo", typeof(int));
            options.Columns.Add("SortOrder", typeof(byte));
            options.Columns.Add(nameof(SurveyOptionInputDTO.OptionText), typeof(string));
            for (int row = 0; row < input.Questions.Count; row++)
            {
                var question = input.Questions[row];
                questions.Rows.Add(row + 1, 0, question.QuestionText.Trim(), (byte)question.QuestionType, row + 1);
                for (int position = 0; position < question.Options.Count; position++)
                {
                    options.Rows.Add(row + 1, (byte)(position + 1), question.Options[position].OptionText.Trim());
                }
            }

            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.EventId, input.EventId, DbType.Int32);
            parameters.Add(Params.Survey.SurveyTitle, input.SurveyTitle.Trim(), DbType.String, size: SurveyLimits.TitleMaxLength);
            parameters.Add(Params.Survey.Questions, questions.AsTableValuedParameter(StoredProcedure.SurveyQuestionListType));
            parameters.Add(Params.Survey.Options, options.AsTableValuedParameter(StoredProcedure.SurveyOptionListType));
            var saved = await dapperHandler.QuerySingleAsync<SurveySaveResult>(StoredProcedure.SurveyManage, parameters, CommandType.StoredProcedure);
            return saved;
        }

        /// <summary>
        /// Stores the server-generated image name of a survey of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: Survey/UploadImage after the file is saved (legacy: the client's name, an anonymous action, defect 3).
        /// Request Flow: SurveyService.UploadImageAsync() -> SurveyRepository.SetImageAsync() -> Donor.usp_Survey_Manage.
        /// Validation Details: None; SurveyImageDTOValidator ran before the action.
        /// Business Logic: Passes the caller's scope, the survey and the name.
        /// Repository Interaction: Donor.usp_Survey_Manage ActionId 9 (DefaultNumber.Nine).
        /// Response Details: The outcome row (Outcome, PreviousFileName).
        /// </remarks>
        /// <param name="surveyId">The survey.</param>
        /// <param name="fileName">The stored name.</param>
        /// <returns>The outcome row.</returns>
        public async Task<SurveyImageSetResult> SetImageAsync(int surveyId, string fileName)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.SurveyId, surveyId, DbType.Int32);
            parameters.Add(Params.Common.Image, fileName, DbType.AnsiString, size: SurveyLimits.ImageNameMaxLength);
            var saved = await dapperHandler.QuerySingleAsync<SurveyImageSetResult>(StoredProcedure.SurveyManage, parameters, CommandType.StoredProcedure);
            return saved;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a survey of the caller: the title and every question change in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Survey and the Default Survey editor (legacy: the question deleted before Save, the dead removed-questions loop, defect 10).
        /// Request Flow: SurveyService -> SurveyRepository.UpdateAsync() -> Donor.usp_Survey_Manage.
        /// Validation Details: None; SurveyUpdateDTOValidator ran before the action.
        /// Business Logic: The questions numbered 1.. in the order given with their saved id (0 = new), the options numbered 1.. per question;
        /// the procedure versions answered questions and refuses a question id that is not of the survey.
        /// Repository Interaction: Donor.usp_Survey_Manage ActionId 2 (DefaultNumber.Two).
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The survey.</param>
        /// <returns>The outcome row.</returns>
        public async Task<OutcomeResult> UpdateAsync(SurveyUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var questions = new DataTable();
            questions.Columns.Add("RowNo", typeof(int));
            questions.Columns.Add(nameof(SurveyQuestionInputDTO.QuestionId), typeof(int));
            questions.Columns.Add(nameof(SurveyQuestionInputDTO.QuestionText), typeof(string));
            questions.Columns.Add(nameof(SurveyQuestionInputDTO.QuestionType), typeof(byte));
            questions.Columns.Add("SortOrder", typeof(int));
            using var options = new DataTable();
            options.Columns.Add("RowNo", typeof(int));
            options.Columns.Add("SortOrder", typeof(byte));
            options.Columns.Add(nameof(SurveyOptionInputDTO.OptionText), typeof(string));
            for (int row = 0; row < input.Questions.Count; row++)
            {
                var question = input.Questions[row];
                questions.Rows.Add(row + 1, question.QuestionId, question.QuestionText.Trim(), (byte)question.QuestionType, row + 1);
                for (int position = 0; position < question.Options.Count; position++)
                {
                    options.Rows.Add(row + 1, (byte)(position + 1), question.Options[position].OptionText.Trim());
                }
            }

            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.SurveyId, input.SurveyId, DbType.Int32);
            parameters.Add(Params.Survey.SurveyTitle, input.SurveyTitle.Trim(), DbType.String, size: SurveyLimits.TitleMaxLength);
            parameters.Add(Params.Survey.Questions, questions.AsTableValuedParameter(StoredProcedure.SurveyQuestionListType));
            parameters.Add(Params.Survey.Options, options.AsTableValuedParameter(StoredProcedure.SurveyOptionListType));
            var outcome = await dapperHandler.QuerySingleAsync<OutcomeResult>(StoredProcedure.SurveyManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Soft-deletes a survey of the caller that has no answer.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete (legacy delete-survey-details: a hard delete by GET without an organisation or answered check, defect 6).
        /// Request Flow: SurveyService -> SurveyRepository.DeleteAsync() -> Donor.usp_Survey_Manage.
        /// Validation Details: None; SurveyKeyDTOValidator ran before the action.
        /// Business Logic: Passes the caller's scope and the survey.
        /// Repository Interaction: Donor.usp_Survey_Manage ActionId 3 (DefaultNumber.Three).
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="key">The survey.</param>
        /// <returns>The outcome row.</returns>
        public async Task<OutcomeResult> DeleteAsync(SurveyKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.SurveyId, key.SurveyId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<OutcomeResult>(StoredProcedure.SurveyManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
