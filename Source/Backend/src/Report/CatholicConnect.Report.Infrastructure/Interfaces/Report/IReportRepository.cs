namespace CatholicConnect.Report.Infrastructure.Interfaces.Report
{
    /// <summary>
    /// Repository interface of the Report microservice.
    /// Repository Responsibility:
    /// - Reads the rows of a report from the database the report names, through its stored procedure.
    /// </summary>
    public interface IReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the rows of a report.
        /// </summary>
        /// <remarks>
        /// Purpose: The one data access of the report engine; every report reads its rows through it.
        /// Request Flow: ReportDefinition.BuildAsync() -> IReportRepository.GetReportRowsAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the values were converted and the scope parameter added by the engine.
        /// Business Logic: Picks the handler of the query's database and runs its stored procedure.
        /// Repository Interaction: ReportDataQuery.Procedure (a StoredProcedure constant), CommandType.StoredProcedure, through IDapperHandler or IEDDapperHandler.
        /// Response Details: The rows mapped by column name to TRow (empty when there are none).
        /// </remarks>
        /// <typeparam name="TRow">The row class of the report.</typeparam>
        /// <param name="query">The database, procedure and parameters.</param>
        /// <returns>The rows of the report.</returns>
        Task<List<TRow>> GetReportRowsAsync<TRow>(ReportDataQuery query);

        #endregion GET Methods
    }
}
