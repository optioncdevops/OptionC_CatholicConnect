namespace CatholicConnect.Donor.Infrastructure.Repositories.SurveyAnswer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ISurveyAnswerRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_SurveyAnswer_Manage through IDapperHandler with the names of Params; the donor is the token's (legacy defect 1); the
    ///   answers travel as a typed list by option id (Donor.SurveyAnswerList; the legacy stored '$'-joined positions, defect 7).
    /// </summary>
    public class SurveyAnswerRepository(IDapperHandler dapperHandler, UserContextData userContext): ISurveyAnswerRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the survey offered to the caller for an event, or null when he may not see the event.
        /// </summary>
        /// <remarks>
        /// Purpose: The post-donation survey dialog (legacy fetch-admin-survey with UserId: no organisation, licence, membership or answered check).
        /// Request Flow: SurveyAnswerService -> SurveyAnswerRepository.GetForEventAsync() -> Donor.usp_SurveyAnswer_Manage.
        /// Validation Details: None; SurveyEventDTOValidator ran before the action.
        /// Business Logic: Result set 1 the event (no row: not visible), 2 the header (no row: nothing offered), 3 the questions, 4 the options.
        /// Repository Interaction: Donor.usp_SurveyAnswer_Manage ActionId 1 (DefaultNumber.One) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The offer, or null.
        /// </remarks>
        /// <param name="key">The event.</param>
        /// <returns>The offer, or null.</returns>
        public async Task<SurveyOfferResult?> GetForEventAsync(SurveyEventDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.EventId, key.EventId, DbType.Int32);
            var offer = await dapperHandler.QueryMultipleAsync(StoredProcedure.SurveyAnswerManage, parameters, async grid =>
            {
                var visible = await grid.ReadFirstOrDefaultAsync<SurveyOfferResult>();
                var header = await grid.ReadFirstOrDefaultAsync<SurveyToAnswerResult>();
                var questions = (await grid.ReadAsync<SurveyAnswerQuestionResult>()).ToList();
                var options = (await grid.ReadAsync<SurveyOptionResult>()).ToList();
                foreach (var question in questions)
                {
                    question.Options = [.. options.Where(option => option.QuestionId == question.QuestionId)];
                }

                header?.Questions = questions;
                visible?.Survey = header;
                return visible;
            }, CommandType.StoredProcedure);
            return offer;
        }

        /// <summary>
        /// Returns one page of the surveys the caller answered.
        /// </summary>
        /// <remarks>
        /// Purpose: The donor's Survey page (legacy fetch-donor-survey with the donor from the browser, the whole list).
        /// Request Flow: SurveyAnswerService -> SurveyAnswerRepository.GetMineAsync() -> Donor.usp_SurveyAnswer_Manage.
        /// Validation Details: None; SurveyQueryDTOValidator ran before the action.
        /// Business Logic: Passes the caller, the search, paging and sort; result set 1 the page, 2 the count.
        /// Repository Interaction: Donor.usp_SurveyAnswer_Manage ActionId 3 (DefaultNumber.Three) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of SurveyHeaderResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<SurveyHeaderResult>> GetMineAsync(SurveyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.SurveyAnswerManage, parameters, async grid => new PagedResult<SurveyHeaderResult> { Items = [.. await grid.ReadAsync<SurveyHeaderResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns the caller's answers of one survey and event, or null when he has none.
        /// </summary>
        /// <remarks>
        /// Purpose: The read-only view (legacy fetch-donor-view-survey with the donor from the browser).
        /// Request Flow: SurveyAnswerService -> SurveyAnswerRepository.GetMyAnswersAsync() -> Donor.usp_SurveyAnswer_Manage.
        /// Validation Details: None; SurveyAnswerKeyDTOValidator ran before the action.
        /// Business Logic: Result set 1 the header, 2 the questions, 3 the options, 4 the answer rows, grouped here into one answer per question.
        /// Repository Interaction: Donor.usp_SurveyAnswer_Manage ActionId 4 (DefaultNumber.Four) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The survey with the answers, or null.
        /// </remarks>
        /// <param name="key">The survey and the event.</param>
        /// <returns>The survey, or null.</returns>
        public async Task<SurveyToAnswerResult?> GetMyAnswersAsync(SurveyAnswerKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SurveyId, key.SurveyId, DbType.Int32);
            parameters.Add(Params.Common.EventId, key.EventId, DbType.Int32);
            var survey = await dapperHandler.QueryMultipleAsync(StoredProcedure.SurveyAnswerManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<SurveyToAnswerResult>();
                var questions = (await grid.ReadAsync<SurveyAnswerQuestionResult>()).ToList();
                var options = (await grid.ReadAsync<SurveyOptionResult>()).ToList();
                var answers = (await grid.ReadAsync<SurveyAnswerRowResult>()).ToList();
                foreach (var question in questions)
                {
                    question.Options = [.. options.Where(option => option.QuestionId == question.QuestionId)];
                }

                header?.Questions = questions;
                header?.Answers = [.. answers.GroupBy(answer => answer.QuestionId).Select(group => new SurveyGivenAnswerResult { QuestionId = group.Key, AnswerText = group.Select(answer => answer.AnswerText).FirstOrDefault(text => !string.IsNullOrEmpty(text)), OptionIds = [.. group.Where(answer => answer.OptionId.HasValue).Select(answer => answer.OptionId!.Value).Distinct()] })];
                return header;
            }, CommandType.StoredProcedure);
            return survey;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the caller's answers.
        /// </summary>
        /// <remarks>
        /// Purpose: Submit (legacy save-donor-survey: the donor from the browser, no check, duplicates, defect 8).
        /// Request Flow: SurveyAnswerService -> SurveyAnswerRepository.SaveAsync() -> Donor.usp_SurveyAnswer_Manage.
        /// Validation Details: None; SurveyAnswerSaveDTOValidator ran before the action.
        /// Business Logic: One list row per text answer and per chosen option (the text trimmed); the procedure checks everything against the
        /// survey offered or shared and saves in one transaction.
        /// Repository Interaction: Donor.usp_SurveyAnswer_Manage ActionId 2 (DefaultNumber.Two).
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The survey, the event and the answers.</param>
        /// <returns>The outcome row.</returns>
        public async Task<OutcomeResult> SaveAsync(SurveyAnswerSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var answers = new DataTable();
            answers.Columns.Add(nameof(SurveyAnswerItemDTO.QuestionId), typeof(int));
            answers.Columns.Add("OptionId", typeof(int));
            answers.Columns.Add(nameof(SurveyAnswerItemDTO.AnswerText), typeof(string));
            foreach (var answer in input.Answers)
            {
                if (!string.IsNullOrWhiteSpace(answer.AnswerText))
                {
                    answers.Rows.Add(answer.QuestionId, DBNull.Value, answer.AnswerText.Trim());
                }

                foreach (int optionId in answer.OptionIds)
                {
                    answers.Rows.Add(answer.QuestionId, optionId, DBNull.Value);
                }

                if (string.IsNullOrWhiteSpace(answer.AnswerText) && answer.OptionIds.Count == 0)
                {
                    answers.Rows.Add(answer.QuestionId, DBNull.Value, DBNull.Value);
                }
            }

            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.SurveyId, input.SurveyId, DbType.Int32);
            parameters.Add(Params.Common.EventId, input.EventId, DbType.Int32);
            parameters.Add(Params.SurveyAnswer.Answers, answers.AsTableValuedParameter(StoredProcedure.SurveyAnswerListType));
            var outcome = await dapperHandler.QuerySingleAsync<OutcomeResult>(StoredProcedure.SurveyAnswerManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods
    }
}
