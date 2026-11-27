namespace CatholicConnect.Donor.Infrastructure.Repositories.SurveyReport
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ISurveyReportRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_SurveyReport_Manage through IDapperHandler with the names of Params; the organisation and the role are the token's
    ///   (legacy fetch-survey-report took the organisation from the browser and fetch-options-values had no scope, defect 1); the answer rows are
    ///   grouped here into one answer per question (the legacy built comma-joined strings in SQL, defect 7).
    /// </summary>
    public class SurveyReportRepository(IDapperHandler dapperHandler, UserContextData userContext): ISurveyReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the surveys of the report picker.
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey Name filter (legacy: every survey of the organisation, deleted ones too, defect 20).
        /// Request Flow: SurveyReportService -> SurveyReportRepository.GetSurveysAsync() -> Donor.usp_SurveyReport_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the token scope.
        /// Repository Interaction: Donor.usp_SurveyReport_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The surveys.
        /// </remarks>
        /// <returns>The surveys.</returns>
        public async Task<List<SurveyReportSurveyResult>> GetSurveysAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<SurveyReportSurveyResult>(StoredProcedure.SurveyReportManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        /// <summary>
        /// Returns the summary of a survey in scope, or null.
        /// </summary>
        /// <remarks>
        /// Purpose: The summary table (legacy: percentages by cursors over split strings, HTML built in SQL, defect 7).
        /// Request Flow: SurveyReportService -> SurveyReportRepository.GetSummaryAsync() -> Donor.usp_SurveyReport_Manage.
        /// Validation Details: None; SurveyReportFilterDTOValidator ran before the action.
        /// Business Logic: Result set 1 the header (no row out of scope), 2 the events, 3 the questions, 4 the options, joined here by question.
        /// Repository Interaction: Donor.usp_SurveyReport_Manage ActionId 2 (DefaultNumber.Two) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The summary, or null.
        /// </remarks>
        /// <param name="filter">The survey and the filters.</param>
        /// <returns>The summary, or null.</returns>
        public async Task<SurveyReportSummaryResult?> GetSummaryAsync(SurveyReportFilterDTO filter)
        {
            ArgumentNullException.ThrowIfNull(filter);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.SurveyId, filter.SurveyId, DbType.Int32);
            parameters.Add(Params.Common.EventId, filter.EventId, DbType.Int32);
            parameters.Add(Params.SurveyReport.QuestionId, filter.QuestionId, DbType.Int32);
            var summary = await dapperHandler.QueryMultipleAsync(StoredProcedure.SurveyReportManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<SurveyReportSummaryResult>();
                var events = (await grid.ReadAsync<SurveyEventResult>()).ToList();
                var questions = (await grid.ReadAsync<SurveyReportQuestionResult>()).ToList();
                var options = (await grid.ReadAsync<SurveyReportOptionResult>()).ToList();
                foreach (var question in questions)
                {
                    question.Options = [.. options.Where(option => option.QuestionId == question.QuestionId)];
                }

                header?.Events = events;
                header?.Questions = questions;
                return header;
            }, CommandType.StoredProcedure);
            return summary;
        }

        /// <summary>
        /// Returns one page of the respondents of a survey in scope, or null.
        /// </summary>
        /// <remarks>
        /// Purpose: The Name / Answer tables of Answered Details and the reports, and the respondents of an option (legacy fetch-options-values:
        /// no scope, a synchronous call, the multiple-choice renderer that skipped later donors, defect 20).
        /// Request Flow: SurveyReportService -> SurveyReportRepository.GetRespondentsAsync() -> Donor.usp_SurveyReport_Manage.
        /// Validation Details: None; SurveyRespondentQueryDTOValidator ran before the action.
        /// Business Logic: Result set 1 the survey (no row out of scope), 2 the page, 3 the count, 4 the answer rows, grouped here by respondent
        /// and question.
        /// Repository Interaction: Donor.usp_SurveyReport_Manage ActionId 3 (DefaultNumber.Three) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of SurveyRespondentResult, or null.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the filters.</param>
        /// <returns>The page, or null.</returns>
        public async Task<PagedResult<SurveyRespondentResult>?> GetRespondentsAsync(SurveyRespondentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.SurveyId, query.SurveyId, DbType.Int32);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            parameters.Add(Params.SurveyReport.QuestionId, query.QuestionId, DbType.Int32);
            parameters.Add(Params.SurveyReport.OptionId, query.OptionId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.SurveyReportManage, parameters, async grid =>
            {
                var key = await grid.ReadFirstOrDefaultAsync<SurveyReportKeyResult>();
                var respondents = (await grid.ReadAsync<SurveyRespondentResult>()).ToList();
                int total = await grid.ReadSingleAsync<int>();
                var rows = (await grid.ReadAsync<SurveyRespondentAnswerRowResult>()).ToList();
                foreach (var respondent in respondents)
                {
                    respondent.Answers = [.. rows.Where(row => row.DonorId == respondent.DonorId && row.EventId == respondent.EventId).GroupBy(row => row.QuestionId).Select(group => new SurveyGivenAnswerResult { QuestionId = group.Key, AnswerText = group.Select(row => row.AnswerText).FirstOrDefault(text => !string.IsNullOrEmpty(text)), OptionIds = [.. group.Where(row => row.OptionId.HasValue).Select(row => row.OptionId!.Value).Distinct()] })];
                }

                return key is null ? null : new PagedResult<SurveyRespondentResult> { Items = respondents, TotalCount = total, PageNumber = query.PageNumber, PageSize = query.PageSize };
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns the rows of the Excel export of a survey in scope, or null.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel (legacy: a client-side HTML table saved as .xls and .doc).
        /// Request Flow: SurveyReportService.ExportAsync() -> SurveyReportRepository.GetExportAsync() -> Donor.usp_SurveyReport_Manage.
        /// Validation Details: None; SurveyReportFilterDTOValidator ran before the action.
        /// Business Logic: Result sets 1 to 4 the summary (no header out of scope), 5 the respondents (at most 10,000), 6 their answer rows.
        /// Repository Interaction: Donor.usp_SurveyReport_Manage ActionId 4 (DefaultNumber.Four) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The rows, or null.
        /// </remarks>
        /// <param name="filter">The survey and the event.</param>
        /// <returns>The rows, or null.</returns>
        public async Task<SurveyReportExportResult?> GetExportAsync(SurveyReportFilterDTO filter)
        {
            ArgumentNullException.ThrowIfNull(filter);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.SurveyId, filter.SurveyId, DbType.Int32);
            parameters.Add(Params.Common.EventId, filter.EventId, DbType.Int32);
            var export = await dapperHandler.QueryMultipleAsync(StoredProcedure.SurveyReportManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<SurveyReportExportResult>();
                var events = (await grid.ReadAsync<SurveyEventResult>()).ToList();
                var questions = (await grid.ReadAsync<SurveyReportQuestionResult>()).ToList();
                var options = (await grid.ReadAsync<SurveyReportOptionResult>()).ToList();
                var respondents = (await grid.ReadAsync<SurveyRespondentResult>()).ToList();
                var rows = (await grid.ReadAsync<SurveyRespondentAnswerRowResult>()).ToList();
                foreach (var question in questions)
                {
                    question.Options = [.. options.Where(option => option.QuestionId == question.QuestionId)];
                }

                foreach (var respondent in respondents)
                {
                    respondent.Answers = [.. rows.Where(row => row.DonorId == respondent.DonorId && row.EventId == respondent.EventId).GroupBy(row => row.QuestionId).Select(group => new SurveyGivenAnswerResult { QuestionId = group.Key, AnswerText = group.Select(row => row.AnswerText).FirstOrDefault(text => !string.IsNullOrEmpty(text)), OptionIds = [.. group.Where(row => row.OptionId.HasValue).Select(row => row.OptionId!.Value).Distinct()] })];
                }

                header?.Events = events;
                header?.Questions = questions;
                header?.Respondents = respondents;
                return header;
            }, CommandType.StoredProcedure);
            return export;
        }

        #endregion GET Methods
    }
}
