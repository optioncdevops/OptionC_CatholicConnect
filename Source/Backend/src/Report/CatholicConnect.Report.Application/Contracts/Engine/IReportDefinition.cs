namespace CatholicConnect.Report.Application.Contracts.Engine
{
    /// <summary>
    /// One report of the catalog. A report is added by writing one class (normally derived from ReportDefinition&lt;TRow&gt;) and registering it in
    /// ServiceExtension as IReportDefinition; the engine lists it, checks its scope, format and parameters, builds it and exports it.
    /// </summary>
    public interface IReportDefinition
    {
        /// <summary>Gets the unique key the client names in an export (letters, digits, dots, hyphens, underscores; for example "Diocese.ParishList").</summary>
        string Key { get; }

        /// <summary>Gets the Title Case title of the report.</summary>
        string Title { get; }

        /// <summary>Gets the tenant the report is limited to; the report runs only for a user whose token carries that claim.</summary>
        ReportScope Scope { get; }

        /// <summary>Gets the formats the report can be exported to.</summary>
        IReadOnlyList<ReportFormat> Formats { get; }

        /// <summary>Gets the parameters of the report, in the order of the filter form; no other parameter is accepted.</summary>
        IReadOnlyList<ReportParameterResult> Parameters { get; }

        /// <summary>
        /// Builds the report for one request.
        /// </summary>
        /// <remarks>
        /// Purpose: Read the report's rows in the user's scope and lay them out.
        /// Request Flow: ReportService.ExportReportAsync() -> IReportDefinition.BuildAsync() -> IReportRepository.GetReportRowsAsync().
        /// Validation Details: The parameters were converted and the scope resolved by the service.
        /// Business Logic: Reads the rows with the scope parameter added; refuses (RowLimitExceeded) when there are more than context.MaxRows.
        /// Repository Interaction: Calls IReportRepository.GetReportRowsAsync() once.
        /// Response Details: The built report (the caller disposes it), or the row-limit refusal.
        /// </remarks>
        /// <param name="context">Scope value, converted parameters and printing details.</param>
        /// <param name="repository">The report repository.</param>
        /// <returns>The build outcome.</returns>
        Task<ReportBuildResult> BuildAsync(ReportRequestContext context, IReportRepository repository);
    }
}
