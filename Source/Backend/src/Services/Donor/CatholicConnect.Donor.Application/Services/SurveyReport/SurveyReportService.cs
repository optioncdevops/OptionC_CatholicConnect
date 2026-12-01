namespace CatholicConnect.Donor.Application.Services.SurveyReport
{
    /// <summary>
    /// Business-logic implementation of ISurveyReportService for the Donor microservice (PHASE.md 1.1 "Reports (D-B.17, D-B.15)").
    /// Service Responsibility:
    /// - Reads the report picker, the summary and the respondents through ISurveyReportRepository (the scope is the token's, in the repository),
    ///   and builds the Excel export through IExcelWorkbookService (BSoft.XlsxForge, decision EV11; the legacy saved a client-side HTML table as
    ///   .xls and .doc, and the Word export is dropped, D-B.28).
    /// </summary>
    public class SurveyReportService(ISurveyReportRepository repository, IExcelWorkbookService excel, UserContextData userContext, ILogger<SurveyReportService> logger): ISurveyReportService
    {
        private const string SummarySheet = "Summary";

        private const string AnswersSheet = "Answers";

        private const string RemovedMark = " (Removed)";

        #region GET Methods

        /// <summary>
        /// Returns the surveys of the report picker.
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey Name filter (legacy: every survey of the organisation from the browser, deleted ones too, defect 20).
        /// Request Flow: SurveyReportController.GetSurveys() -> SurveyReportService.GetSurveysAsync() -> ISurveyReportRepository.GetSurveysAsync().
        /// Validation Details: None.
        /// Business Logic: The Admin's event surveys and his organisation's own default survey, and the shared default survey when it has answers for his events.
        /// Repository Interaction: Calls ISurveyReportRepository.GetSurveysAsync() (Donor.usp_SurveyReport_Manage ActionId 1).
        /// Response Details: Success "Data Retrieved Successfully." with the surveys; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the surveys.</returns>
        public async Task<ResultArgs> GetSurveysAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetSurveysAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SurveyReportFailed, 0, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the summary of a survey in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The summary table of the reports and the questions of Answered Details (legacy: no scope, percentages as HTML from SQL).
        /// Request Flow: SurveyReportController.GetSummary() -> SurveyReportService.GetSummaryAsync() -> ISurveyReportRepository.GetSummaryAsync().
        /// Validation Details: SurveyReportFilterDTOValidator ran before the action.
        /// Business Logic: No summary (a survey out of scope) -> NotFound "No Record Found.".
        /// Repository Interaction: Calls ISurveyReportRepository.GetSummaryAsync() (Donor.usp_SurveyReport_Manage ActionId 2).
        /// Response Details: Success "Data Retrieved Successfully." with the SurveyReportSummaryResult; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="filter">The survey and the filters.</param>
        /// <returns>ResultArgs with the summary.</returns>
        public async Task<ResultArgs> GetSummaryAsync(SurveyReportFilterDTO filter)
        {
            ArgumentNullException.ThrowIfNull(filter);
            var result = new ResultArgs();
            try
            {
                var summary = await repository.GetSummaryAsync(filter);
                result.ResultData = summary;
                result.StatusCode = summary is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                result.StatusMessage = summary is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SurveyReportFailed, filter.SurveyId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the respondents of a survey in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Name / Answer tables and the option filter (legacy fetch-options-values: no scope, synchronous, later donors skipped).
        /// Request Flow: SurveyReportController.GetRespondents() -> SurveyReportService.GetRespondentsAsync() -> ISurveyReportRepository.GetRespondentsAsync().
        /// Validation Details: SurveyRespondentQueryDTOValidator ran before the action.
        /// Business Logic: No page (a survey out of scope) -> NotFound "No Record Found."; an empty page is a success.
        /// Repository Interaction: Calls ISurveyReportRepository.GetRespondentsAsync() (Donor.usp_SurveyReport_Manage ActionId 3).
        /// Response Details: Success "Data Retrieved Successfully." with the PagedResult; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and the filters.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetRespondentsAsync(SurveyRespondentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var page = await repository.GetRespondentsAsync(query);
                result.ResultData = page;
                result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SurveyReportFailed, query.SurveyId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Builds the Excel workbook of a survey in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel of the reports (legacy: a client-side HTML table; the Word export is dropped, D-B.28).
        /// Request Flow: SurveyReportController.Export() -> SurveyReportService.ExportAsync() -> ISurveyReportRepository.GetExportAsync() and IExcelWorkbookService.CreateWorkbook().
        /// Validation Details: SurveyReportFilterDTOValidator ran before the action.
        /// Business Logic: No rows (a survey out of scope) -> NotFound "No Record Found.". Else two sheets: "Summary" (Sno, Question, Answered
        /// Count, Option - Answered Count (Percentage); a removed question is marked) and "Answers" (Name, Event and one column per question: the
        /// text, or the chosen option texts joined with ", "); at most 10,000 respondents.
        /// Repository Interaction: Calls ISurveyReportRepository.GetExportAsync() (Donor.usp_SurveyReport_Manage ActionId 4).
        /// Response Details: Success with a FileDownloadResult (SurveyReport.xlsx); NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="filter">The survey and the event.</param>
        /// <returns>ResultArgs with the file.</returns>
        public async Task<ResultArgs> ExportAsync(SurveyReportFilterDTO filter)
        {
            ArgumentNullException.ThrowIfNull(filter);
            var result = new ResultArgs();
            try
            {
                var export = await repository.GetExportAsync(filter);
                if (export is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                    return result;
                }

                List<IReadOnlyList<string?>> summaryRows = [["Sno", "Question", "Answered Count", "Option - Answered Count (Percentage)"]];
                for (int index = 0; index < export.Questions.Count; index++)
                {
                    var question = export.Questions[index];
                    string options = string.Join(", ", question.Options.Select(option => $"{option.OptionText} - {option.AnsweredCount.ToString(CultureInfo.InvariantCulture)} ({option.Percentage.ToString("0.00", CultureInfo.InvariantCulture)}%)"));
                    summaryRows.Add([(index + 1).ToString(CultureInfo.InvariantCulture), question.IsRemoved ? question.QuestionText + RemovedMark : question.QuestionText, question.AnsweredCount.ToString(CultureInfo.InvariantCulture), options]);
                }

                List<string?> header = ["Name", "Event"];
                header.AddRange(export.Questions.Select(question => question.IsRemoved ? question.QuestionText + RemovedMark : question.QuestionText));
                List<IReadOnlyList<string?>> answerRows = [header];
                foreach (var respondent in export.Respondents)
                {
                    List<string?> row = [respondent.DonorName, respondent.EventName];
                    foreach (var question in export.Questions)
                    {
                        var answer = respondent.Answers.Find(item => item.QuestionId == question.QuestionId);
                        row.Add(answer is null ? null : answer.OptionIds.Count == 0 ? answer.AnswerText : string.Join(", ", question.Options.Where(option => answer.OptionIds.Contains(option.OptionId)).Select(option => option.OptionText)));
                    }

                    answerRows.Add(row);
                }

                byte[] content = excel.CreateWorkbook([new ExcelSheetData { Name = SummarySheet, Rows = summaryRows, BoldFirstRow = true }, new ExcelSheetData { Name = AnswersSheet, Rows = answerRows, BoldFirstRow = true }]);
                result.ResultData = new FileDownloadResult { Content = content, ContentType = SurveyLimits.ExportContentType, FileName = SurveyLimits.ExportFileName };
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SurveyReportFailed, filter.SurveyId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
