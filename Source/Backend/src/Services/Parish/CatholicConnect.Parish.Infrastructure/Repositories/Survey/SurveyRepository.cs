namespace CatholicConnect.Parish.Infrastructure.Repositories.Survey
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ISurveyRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Survey_Manage and Parish.usp_SurveyQuestion_Manage through IDapperHandler for the parish and the user of UserContextData; the options
    ///   travel as Parish.SurveyOptionType on the add and the update of a question; only Result DTOs leave this layer.
    /// </summary>
    public class SurveyRepository(IDapperHandler dapperHandler, UserContextData userContext): ISurveyRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the surveys of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Survey grid.
        /// Request Flow: ISurveyService.GetSurveysAsync() -> ISurveyRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the parish, the paging, search and sort as given; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of SurveyListResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<SurveyListResult>> GetListAsync(SurveyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.SurveyManage, parameters, async grid => new PagedResult<SurveyListResult>
            {
                Items = [.. await grid.ReadAsync<SurveyListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one survey of the signed-in user's parish with its live question count.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: ISurveyService.GetSurveyAsync() -> ISurveyRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A survey of another parish is not found.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The survey, or null.
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <returns>The survey, or null.</returns>
        public async Task<SurveyResult?> GetByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var survey = await dapperHandler.QueryFirstOrDefaultAsync<SurveyResult>(StoredProcedure.SurveyManage, parameters, CommandType.StoredProcedure);
            return survey;
        }

        /// <summary>
        /// Reads the live questions of one survey of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Questions card of the survey form.
        /// Request Flow: ISurveyService.GetQuestionsAsync() -> ISurveyRepository.GetQuestionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The questions of a survey of another parish, or of a deleted one, are not read; the option texts come joined.
        /// Repository Interaction: Runs StoredProcedure.SurveyQuestionManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryAsync.
        /// Response Details: The questions by order.
        /// </remarks>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>The questions by order.</returns>
        public async Task<List<SurveyQuestionListResult>> GetQuestionsAsync(int surveyId)
        {
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.Survey.SurveyId, surveyId, DbType.Int32);
            var questions = await dapperHandler.QueryAsync<SurveyQuestionListResult>(StoredProcedure.SurveyQuestionManage, parameters, CommandType.StoredProcedure);
            return [.. questions];
        }

        /// <summary>
        /// Reads one question of a survey of the signed-in user's parish with its live options.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the question dialog.
        /// Request Flow: ISurveyService.GetQuestionAsync() -> ISurveyRepository.GetQuestionByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A question of another parish, of a deleted survey or a deleted one answers no result set.
        /// Repository Interaction: Runs StoredProcedure.SurveyQuestionManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync
        /// (the question, then its options).
        /// Response Details: The question with its options, or null.
        /// </remarks>
        /// <param name="id">The question identifier.</param>
        /// <returns>The question, or null.</returns>
        public async Task<SurveyQuestionResult?> GetQuestionByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var question = await dapperHandler.QueryMultipleAsync(StoredProcedure.SurveyQuestionManage, parameters, async grid =>
            {
                if (grid.IsConsumed)
                {
                    return null;
                }

                var row = await grid.ReadFirstOrDefaultAsync<SurveyQuestionResult>();
                row?.Options = [.. await grid.ReadAsync<SurveyQuestionOptionResult>()];
                return row;
            }, CommandType.StoredProcedure);
            return question;
        }

        /// <summary>
        /// Reads the results of one survey of the signed-in user's parish: the survey with its response count, its live questions with the number of responses
        /// that answered each, and the options with the times each was chosen (a removed option that was chosen included).
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Survey Results page.
        /// Request Flow: ISurveyService.GetResultsAsync() -> ISurveyRepository.GetResultsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A survey of another parish or a deleted one answers empty result sets (null here); the options are attached to their questions here; no name of a
        /// person is read.
        /// Repository Interaction: Runs StoredProcedure.SurveyResponseManage with ActionId DefaultNumber.Four (results) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The results, or null.
        /// </remarks>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>The results, or null.</returns>
        public async Task<SurveyResultsResult?> GetResultsAsync(int surveyId)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Survey.SurveyId, surveyId, DbType.Int32);
            var results = await dapperHandler.QueryMultipleAsync(StoredProcedure.SurveyResponseManage, parameters, async grid =>
            {
                if (grid.IsConsumed)
                {
                    return null;
                }

                var survey = await grid.ReadFirstOrDefaultAsync<SurveyResultsResult>();
                List<SurveyQuestionResultsResult> questions = [.. await grid.ReadAsync<SurveyQuestionResultsResult>()];
                var options = (await grid.ReadAsync<SurveyOptionCountResult>()).ToLookup(option => option.QuestionId);
                questions.ForEach(question => question.Options = [.. options[question.Id]]);
                survey?.Questions = questions;
                return survey;
            }, CommandType.StoredProcedure);
            return results;
        }

        /// <summary>
        /// Reads one page of the text answers of one question of a survey of the signed-in user's parish, the latest first.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the text answers grid of a question on the Survey Results page.
        /// Request Flow: ISurveyService.GetTextAnswersAsync() -> ISurveyRepository.GetTextAnswersAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: A question of another parish answers an empty page; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.SurveyResponseManage with ActionId DefaultNumber.Five (text answers) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of SurveyTextAnswerResult.
        /// </remarks>
        /// <param name="query">The question and the paging values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<SurveyTextAnswerResult>> GetTextAnswersAsync(SurveyTextAnswerQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.Survey.QuestionId, query.QuestionId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.SurveyResponseManage, parameters, async grid => new PagedResult<SurveyTextAnswerResult>
            {
                Items = [.. await grid.ReadAsync<SurveyTextAnswerResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a survey to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ISurveyService.AddSurveyAsync() -> ISurveyRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId (the procedure stamps CreatedBy with it); the procedure checks the name in
        /// the parish.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a SurveySaveStatus.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public async Task<SurveySaveResult> AddAsync(SurveyDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One);
            AddSurveyParameters(parameters, input);
            var outcome = await dapperHandler.QuerySingleAsync<SurveySaveResult>(StoredProcedure.SurveyManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Adds a question with its options to a survey of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add dialog of a question.
        /// Request Flow: ISurveyService.AddQuestionAsync() -> ISurveyRepository.AddQuestionAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId; the procedure checks the survey of the parish, the options against the field type and
        /// the text in the survey, and writes the question and its options in one transaction.
        /// Repository Interaction: Runs StoredProcedure.SurveyQuestionManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a SurveySaveStatus.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public async Task<SurveySaveResult> AddQuestionAsync(SurveyQuestionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var options = ToOptionTable(input.Options);
            var parameters = Scope(DefaultNumber.One);
            parameters.Add(Params.Survey.SurveyId, input.SurveyId, DbType.Int32);
            AddQuestionParameters(parameters, input);
            parameters.Add(Params.Survey.Options, options.AsTableValuedParameter(StoredProcedure.SurveyOptionType));
            var outcome = await dapperHandler.QuerySingleAsync<SurveySaveResult>(StoredProcedure.SurveyQuestionManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a survey of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ISurveyService.UpdateSurveyAsync() -> ISurveyRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId (the procedure stamps UpdatedBy with it).
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a SurveySaveStatus.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<SurveySaveResult> UpdateAsync(SurveyUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddSurveyParameters(parameters, input);
            var outcome = await dapperHandler.QuerySingleAsync<SurveySaveResult>(StoredProcedure.SurveyManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Updates a question of a survey of the signed-in user's parish and its options.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit dialog of a question.
        /// Request Flow: ISurveyService.UpdateQuestionAsync() -> ISurveyRepository.UpdateQuestionAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The survey is not sent: the procedure takes it from the stored row. The options are matched by their text (a kept text keeps its
        /// row, a new one is added, a removed one is soft deleted) in one transaction.
        /// Repository Interaction: Runs StoredProcedure.SurveyQuestionManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a SurveySaveStatus.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<SurveySaveResult> UpdateQuestionAsync(SurveyQuestionUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var options = ToOptionTable(input.Options);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddQuestionParameters(parameters, input);
            parameters.Add(Params.Survey.Options, options.AsTableValuedParameter(StoredProcedure.SurveyOptionType));
            var outcome = await dapperHandler.QuerySingleAsync<SurveySaveResult>(StoredProcedure.SurveyQuestionManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a survey of the signed-in user's parish with its questions.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: ISurveyService.DeleteSurveyAsync() -> ISurveyRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId; the procedure deletes the survey and its questions in one transaction.
        /// Repository Interaction: Runs StoredProcedure.SurveyManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a SurveySaveStatus.
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<SurveySaveResult> DeleteAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<SurveySaveResult>(StoredProcedure.SurveyManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Deletes (soft delete) a question of a survey of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Questions card.
        /// Request Flow: ISurveyService.DeleteQuestionAsync() -> ISurveyRepository.DeleteQuestionAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId; the options stay with the soft-deleted row.
        /// Repository Interaction: Runs StoredProcedure.SurveyQuestionManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a SurveySaveStatus.
        /// </remarks>
        /// <param name="id">The question identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<SurveySaveResult> DeleteQuestionAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<SurveySaveResult>(StoredProcedure.SurveyQuestionManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the parish and the user of the token.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Adds the columns the add and the update of a survey share.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        public static void AddSurveyParameters(DynamicParameters parameters, SurveyDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: SurveyLimits.NameMaxLength);
            parameters.Add(Params.Survey.Description, input.Description, DbType.String, size: SurveyLimits.DescriptionMaxLength);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
        }

        /// <summary>
        /// Adds the columns the add and the update of a question share: the text, the field type, the required flag and the order.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        public static void AddQuestionParameters(DynamicParameters parameters, SurveyQuestionDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.Survey.QuestionText, input.QuestionText, DbType.String, size: SurveyLimits.QuestionTextMaxLength);
            parameters.Add(Params.Survey.FieldType, (byte)input.FieldType, DbType.Byte);
            parameters.Add(Params.Survey.IsRequired, input.IsRequired, DbType.Boolean);
            parameters.Add(Params.Survey.SortOrder, input.SortOrder, DbType.Int32);
        }

        /// <summary>
        /// Builds the table-valued parameter of the options of a question (Parish.SurveyOptionType): each text with its position, from 1, as its order.
        /// </summary>
        /// <param name="options">The option texts in their order.</param>
        /// <returns>The table to pass as StoredProcedure.SurveyOptionType.</returns>
        public static DataTable ToOptionTable(IEnumerable<string> options)
        {
            ArgumentNullException.ThrowIfNull(options);
            var table = new DataTable();
            table.Columns.Add(nameof(SurveyQuestionOptionResult.SortOrder), typeof(int));
            table.Columns.Add(nameof(SurveyQuestionOptionResult.OptionText), typeof(string));
            int order = 0;
            foreach (string option in options)
            {
                order++;
                table.Rows.Add(order, option);
            }

            return table;
        }

        #endregion Helpers
    }
}
