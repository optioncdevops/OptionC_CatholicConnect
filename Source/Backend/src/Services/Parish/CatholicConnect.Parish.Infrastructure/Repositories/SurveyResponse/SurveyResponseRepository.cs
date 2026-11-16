namespace CatholicConnect.Parish.Infrastructure.Repositories.SurveyResponse
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ISurveyResponseRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_SurveyResponse_Manage through IDapperHandler for the parish and the user of UserContextData; the answers travel as
    ///   Parish.SurveyAnswerType; only Result DTOs leave this layer.
    /// </summary>
    public class SurveyResponseRepository(IDapperHandler dapperHandler, UserContextData userContext): ISurveyResponseRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the open surveys of the signed-in user's parish with the caller's answered flag.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Survey Form list.
        /// Request Flow: ISurveyResponseService.GetOpenSurveysAsync() -> ISurveyResponseRepository.GetOpenAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the parish, the user, the paging and the search; a survey is open when it is live, active and has a live question.
        /// Repository Interaction: Runs StoredProcedure.SurveyResponseManage with ActionId DefaultNumber.One (open list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of OpenSurveyResult.
        /// </remarks>
        /// <param name="query">The paging and search values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<OpenSurveyResult>> GetOpenAsync(OpenSurveyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.One);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.SurveyResponseManage, parameters, async grid => new PagedResult<OpenSurveyResult>
            {
                Items = [.. await grid.ReadAsync<OpenSurveyResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the form of one open survey of the signed-in user's parish: the survey with the caller's state, its live questions and their live options.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Survey Form of one survey.
        /// Request Flow: ISurveyResponseService.GetFormAsync() -> ISurveyResponseRepository.GetFormAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A survey that is not open answers empty result sets (null here); the options are attached to their questions here.
        /// Repository Interaction: Runs StoredProcedure.SurveyResponseManage with ActionId DefaultNumber.Two (form) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The form, or null.
        /// </remarks>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>The form, or null.</returns>
        public async Task<SurveyFormResult?> GetFormAsync(int surveyId)
        {
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Survey.SurveyId, surveyId, DbType.Int32);
            var form = await dapperHandler.QueryMultipleAsync(StoredProcedure.SurveyResponseManage, parameters, async grid =>
            {
                if (grid.IsConsumed)
                {
                    return null;
                }

                var survey = await grid.ReadFirstOrDefaultAsync<SurveyFormResult>();
                List<SurveyFormQuestionResult> questions = [.. await grid.ReadAsync<SurveyFormQuestionResult>()];
                var options = (await grid.ReadAsync<SurveyFormOptionResult>()).ToLookup(option => option.QuestionId);
                questions.ForEach(question => question.Options = [.. options[question.Id]]);
                survey?.Questions = questions;
                return survey;
            }, CommandType.StoredProcedure);
            return form;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the caller's answers to one open survey of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Send the Survey Form.
        /// Request Flow: ISurveyResponseService.SaveAsync() -> ISurveyResponseRepository.SaveAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId as the person answering; the procedure checks that the survey is open, that the caller has
        /// not answered it, the answers against the questions and the required questions, and writes the response and its answers in one transaction.
        /// Repository Interaction: Runs StoredProcedure.SurveyResponseManage with ActionId DefaultNumber.Three (save) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new response identifier, or a SurveyResponseSaveStatus.
        /// </remarks>
        /// <param name="input">The survey and the answers.</param>
        /// <returns>The outcome.</returns>
        public async Task<SurveySaveResult> SaveAsync(SurveyResponseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var answers = ToAnswerTable(input.Answers);
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Survey.SurveyId, input.SurveyId, DbType.Int32);
            parameters.Add(Params.SurveyResponse.Answers, answers.AsTableValuedParameter(StoredProcedure.SurveyAnswerType));
            var outcome = await dapperHandler.QuerySingleAsync<SurveySaveResult>(StoredProcedure.SurveyResponseManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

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
        /// Builds the table-valued parameter of the answers of a response (Parish.SurveyAnswerType) as sent: the procedure refuses a row with both an option
        /// and a text, or with neither.
        /// </summary>
        /// <param name="answers">The answers.</param>
        /// <returns>The table to pass as StoredProcedure.SurveyAnswerType.</returns>
        public static DataTable ToAnswerTable(IEnumerable<SurveyAnswerDTO> answers)
        {
            ArgumentNullException.ThrowIfNull(answers);
            var table = new DataTable();
            table.Columns.Add(nameof(SurveyAnswerDTO.QuestionId), typeof(int));
            table.Columns.Add(nameof(SurveyAnswerDTO.OptionId), typeof(int));
            table.Columns.Add(nameof(SurveyAnswerDTO.AnswerText), typeof(string));
            foreach (var answer in answers)
            {
                table.Rows.Add(answer.QuestionId, (object?)answer.OptionId ?? DBNull.Value, (object?)answer.AnswerText ?? DBNull.Value);
            }

            return table;
        }

        #endregion Helpers
    }
}
