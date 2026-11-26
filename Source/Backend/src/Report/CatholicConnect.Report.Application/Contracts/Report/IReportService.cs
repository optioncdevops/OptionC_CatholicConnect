namespace CatholicConnect.Report.Application.Contracts.Report
{
    /// <summary>
    /// Service contract of the Report microservice.
    /// Acts as the business-logic layer between ReportController and the report engine (catalog, parameter binder, definitions, renderer).
    /// Responsibility:
    /// - Lists the reports the signed-in user may run.
    /// - Runs one report in the signed-in user's scope and returns the file.
    /// </summary>
    public interface IReportService
    {
        #region GET Methods

        /// <summary>
        /// Lists the reports the signed-in user may run.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the report menu and the filter form of the client.
        /// Request Flow: ReportController -> IReportService.GetReportsAsync() -> IReportCatalog.GetDefinitions().
        /// Validation Details: The user must be signed in and active.
        /// Business Logic: Only reports whose scope claim the user's token carries are listed.
        /// Repository Interaction: None; the catalog is in memory.
        /// Response Details: ResultArgs with the list of ReportCatalogResult (possibly empty), UnAuthorized or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the reports.</returns>
        Task<ResultArgs> GetReportsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Runs one report in the signed-in user's scope and returns it as a file.
        /// </summary>
        /// <remarks>
        /// Purpose: Download, show or print a report.
        /// Request Flow: ReportController -> IReportService.ExportReportAsync() -> IReportDefinition.BuildAsync() -> IReportRepository -> IReportRenderer.
        /// Validation Details: The request shape was validated before the action; here the user, the report, its scope, its format and its parameters.
        /// Business Logic: The scope value comes from the token only; parameters are converted strictly; more rows than Report:MaxRows are refused.
        /// Repository Interaction: The definition reads its rows through IReportRepository.GetReportRowsAsync().
        /// Response Details: ResultArgs with a FileDownloadResult; UnAuthorized, NotFound, Forbidden, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">Report key, format, inline flag and parameter values.</param>
        /// <param name="cancellationToken">Cancels the render when the client goes away.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> ExportReportAsync(ReportExportDTO input, CancellationToken cancellationToken);

        #endregion POST Methods
    }
}
