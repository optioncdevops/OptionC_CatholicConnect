namespace CatholicConnect.Donor.Infrastructure.Interfaces.SurveyReport
{
    /// <summary>
    /// Data access of the survey reports and answered details (Donor.usp_SurveyReport_Manage, script 031). The caller's organisation and role
    /// come from UserContextData inside the implementation; the procedure keeps every read in scope.
    /// </summary>
    public interface ISurveyReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the surveys of the report picker.
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey Name filter of Survey Report and Default Survey Report.
        /// Request Flow: SurveyReportService.GetSurveysAsync() -> ISurveyReportRepository.GetSurveysAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: By role, in the procedure.
        /// Repository Interaction: Donor.usp_SurveyReport_Manage ActionId 1.
        /// Response Details: The surveys.
        /// </remarks>
        /// <returns>The surveys.</returns>
        Task<List<SurveyReportSurveyResult>> GetSurveysAsync();

        /// <summary>
        /// Returns the summary of a survey in scope, or null.
        /// </summary>
        /// <remarks>
        /// Purpose: The summary table of the reports and the questions of Answered Details.
        /// Request Flow: SurveyReportService.GetSummaryAsync() -> ISurveyReportRepository.GetSummaryAsync() -> SQL Server.
        /// Validation Details: None; SurveyReportFilterDTOValidator ran before the action.
        /// Business Logic: Counts by option id.
        /// Repository Interaction: Donor.usp_SurveyReport_Manage ActionId 2.
        /// Response Details: The summary, or null.
        /// </remarks>
        /// <param name="filter">The survey and the filters.</param>
        /// <returns>The summary, or null.</returns>
        Task<SurveyReportSummaryResult?> GetSummaryAsync(SurveyReportFilterDTO filter);

        /// <summary>
        /// Returns one page of the respondents of a survey in scope, or null.
        /// </summary>
        /// <remarks>
        /// Purpose: The Name / Answer tables and the option filter.
        /// Request Flow: SurveyReportService.GetRespondentsAsync() -> ISurveyReportRepository.GetRespondentsAsync() -> SQL Server.
        /// Validation Details: None; SurveyRespondentQueryDTOValidator ran before the action.
        /// Business Logic: One row per donor and event.
        /// Repository Interaction: Donor.usp_SurveyReport_Manage ActionId 3.
        /// Response Details: The page, or null.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the filters.</param>
        /// <returns>The page, or null.</returns>
        Task<PagedResult<SurveyRespondentResult>?> GetRespondentsAsync(SurveyRespondentQueryDTO query);

        /// <summary>
        /// Returns the rows of the Excel export of a survey in scope, or null.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel.
        /// Request Flow: SurveyReportService.ExportAsync() -> ISurveyReportRepository.GetExportAsync() -> SQL Server.
        /// Validation Details: None; SurveyReportFilterDTOValidator ran before the action.
        /// Business Logic: At most 10,000 respondents.
        /// Repository Interaction: Donor.usp_SurveyReport_Manage ActionId 4.
        /// Response Details: The rows, or null.
        /// </remarks>
        /// <param name="filter">The survey and the event.</param>
        /// <returns>The rows, or null.</returns>
        Task<SurveyReportExportResult?> GetExportAsync(SurveyReportFilterDTO filter);

        #endregion GET Methods
    }
}
