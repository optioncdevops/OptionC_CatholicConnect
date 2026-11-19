namespace CatholicConnect.Donor.Application.Contracts.SurveyReport
{
    /// <summary>
    /// Business logic of the survey reports and answered details (Survey Answered Details, Survey Report, Default Survey Report, the Excel
    /// export), PHASE.md 1.1 "Reports"; items D-B.15, D-B.17.
    /// </summary>
    public interface ISurveyReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns the surveys of the report picker.
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey Name filter.
        /// Request Flow: SurveyReportController.GetSurveys() -> ISurveyReportService.GetSurveysAsync() -> ISurveyReportRepository.GetSurveysAsync().
        /// Validation Details: None.
        /// Business Logic: By role.
        /// Repository Interaction: Calls ISurveyReportRepository.GetSurveysAsync().
        /// Response Details: Success with the surveys; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the surveys.</returns>
        Task<ResultArgs> GetSurveysAsync();

        /// <summary>
        /// Returns the summary of a survey in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The summary table and the questions of Answered Details.
        /// Request Flow: SurveyReportController.GetSummary() -> ISurveyReportService.GetSummaryAsync() -> ISurveyReportRepository.GetSummaryAsync().
        /// Validation Details: SurveyReportFilterDTOValidator ran before the action.
        /// Business Logic: Out of scope is NotFound.
        /// Repository Interaction: Calls ISurveyReportRepository.GetSummaryAsync().
        /// Response Details: Success with the summary; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="filter">The survey and the filters.</param>
        /// <returns>ResultArgs with the summary.</returns>
        Task<ResultArgs> GetSummaryAsync(SurveyReportFilterDTO filter);

        /// <summary>
        /// Returns one page of the respondents of a survey in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Name / Answer tables and the option filter.
        /// Request Flow: SurveyReportController.GetRespondents() -> ISurveyReportService.GetRespondentsAsync() -> ISurveyReportRepository.GetRespondentsAsync().
        /// Validation Details: SurveyRespondentQueryDTOValidator ran before the action.
        /// Business Logic: Out of scope is NotFound.
        /// Repository Interaction: Calls ISurveyReportRepository.GetRespondentsAsync().
        /// Response Details: Success with the page; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the filters.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetRespondentsAsync(SurveyRespondentQueryDTO query);

        /// <summary>
        /// Builds the Excel workbook of a survey in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel.
        /// Request Flow: SurveyReportController.Export() -> ISurveyReportService.ExportAsync() -> ISurveyReportRepository.GetExportAsync() and IExcelWorkbookService.
        /// Validation Details: SurveyReportFilterDTOValidator ran before the action.
        /// Business Logic: A summary sheet and an answers sheet.
        /// Repository Interaction: Calls ISurveyReportRepository.GetExportAsync().
        /// Response Details: Success with a FileDownloadResult; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="filter">The survey and the event.</param>
        /// <returns>ResultArgs with the file.</returns>
        Task<ResultArgs> ExportAsync(SurveyReportFilterDTO filter);

        #endregion GET Methods
    }
}
