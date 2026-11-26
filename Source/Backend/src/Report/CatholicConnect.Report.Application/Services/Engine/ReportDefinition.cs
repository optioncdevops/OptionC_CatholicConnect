namespace CatholicConnect.Report.Application.Services.Engine
{
    /// <summary>
    /// Base class of a report whose data is one list of rows read by one stored procedure. A report derives from it, names its key, title, scope,
    /// database and procedure, declares its parameters and lays out the rows in CreateReport (with TabularReportBuilder or an own XtraReport). The base
    /// class owns the security of the query: it passes only the declared, converted parameters and always adds the scope parameter with the value of
    /// the signed-in user's token, so a report cannot read another tenant's data by forgetting it.
    /// </summary>
    /// <typeparam name="TRow">The row class the procedure's columns map to.</typeparam>
    public abstract class ReportDefinition<TRow>: IReportDefinition
    {
        /// <summary>Gets the unique key of the report.</summary>
        public abstract string Key { get; }

        /// <summary>Gets the Title Case title of the report.</summary>
        public abstract string Title { get; }

        /// <summary>Gets the tenant the report is limited to.</summary>
        public abstract ReportScope Scope { get; }

        /// <summary>Gets the formats the report can be exported to; every format unless a report narrows them.</summary>
        public virtual IReadOnlyList<ReportFormat> Formats { get; } = [ReportFormat.Pdf, ReportFormat.Xlsx, ReportFormat.Csv, ReportFormat.Docx];

        /// <summary>Gets the parameters of the report; none unless a report declares them.</summary>
        public virtual IReadOnlyList<ReportParameterResult> Parameters { get; } = [];

        /// <summary>Gets the database that holds the report's data.</summary>
        protected abstract ReportDatabase Database { get; }

        /// <summary>Gets the stored procedure that reads the rows (a StoredProcedure constant); it filters by the scope parameter.</summary>
        protected abstract string Procedure { get; }

        /// <summary>
        /// Builds the report for one request.
        /// </summary>
        /// <remarks>
        /// Purpose: Read the rows in the user's scope and lay them out.
        /// Request Flow: ReportService.ExportReportAsync() -> ReportDefinition.BuildAsync() -> IReportRepository.GetReportRowsAsync() -> CreateReport().
        /// Validation Details: The parameter values were converted by IReportParameterBinder and the scope resolved by the service.
        /// Business Logic: Asks for the rows with the report's scope and context.ScopeId (the repository adds them as the scope parameter, so a report
        /// cannot forget it), the values of its declared parameters only, and a cap of context.MaxRows + 1 (the procedure returns at most that many rows,
        /// TOP (@MaxRows), so an over-broad query never buffers more); refuses when there are more than context.MaxRows, so nothing large is laid out;
        /// otherwise lays them out with CreateReport.
        /// Repository Interaction: Calls IReportRepository.GetReportRowsAsync() once with Database and Procedure.
        /// Response Details: The built report and the row count, or RowLimitExceeded with the row count.
        /// </remarks>
        /// <param name="context">Scope value, converted parameters and printing details.</param>
        /// <param name="repository">The report repository.</param>
        /// <returns>The build outcome.</returns>
        public async Task<ReportBuildResult> BuildAsync(ReportRequestContext context, IReportRepository repository)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(repository);

            var values = Parameters.ToDictionary(parameter => parameter.Name, parameter => context.Parameters.GetValueOrDefault(parameter.Name), StringComparer.OrdinalIgnoreCase);
            var rows = await repository.GetReportRowsAsync<TRow>(new ReportDataQuery { Database = Database, Procedure = Procedure, Scope = Scope, ScopeId = context.ScopeId, MaxRows = context.MaxRows + 1, Values = values });
            if (rows.Count > context.MaxRows)
            {
                return new ReportBuildResult { RowLimitExceeded = true, RowCount = rows.Count };
            }

            return new ReportBuildResult { Report = CreateReport(context, rows), RowCount = rows.Count };
        }

        /// <summary>
        /// Lays out the rows of the report.
        /// </summary>
        /// <param name="context">Scope value, converted parameters and printing details (title line, printed by).</param>
        /// <param name="rows">The rows read in the user's scope; at most context.MaxRows.</param>
        /// <returns>The report, bound to the rows; the caller disposes it.</returns>
        protected abstract XtraReport CreateReport(ReportRequestContext context, List<TRow> rows);
    }
}
