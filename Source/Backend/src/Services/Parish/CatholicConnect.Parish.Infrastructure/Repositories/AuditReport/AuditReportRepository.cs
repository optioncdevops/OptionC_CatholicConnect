namespace CatholicConnect.Parish.Infrastructure.Repositories.AuditReport
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IAuditReportRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_AuditReport_Yearly through IDapperHandler for the parish of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class AuditReportRepository(IDapperHandler dapperHandler, UserContextData userContext): IAuditReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the counts of the signed-in user's parish per year: the families registered, the baptisms, the confirmations and the matrimonies.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Audit Report chart and table.
        /// Request Flow: IAuditReportService.GetYearlyAsync() -> IAuditReportRepository.GetYearlyAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran (the procedure answers no row for a wrong range).
        /// Business Logic: Passes the parish, the years and the category; the live rows are counted by their own date (registration, sacrament).
        /// Repository Interaction: Runs StoredProcedure.AuditReportYearly through IDapperHandler.QueryAsync.
        /// Response Details: One row per year (at most 50).
        /// </remarks>
        /// <param name="query">The years and the category.</param>
        /// <returns>One row per year, in order.</returns>
        public async Task<List<AuditReportYearResult>> GetYearlyAsync(AuditReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.AuditReport.FromYear, query.FromYear, DbType.Int32);
            parameters.Add(Params.AuditReport.ToYear, query.ToYear, DbType.Int32);
            parameters.Add(Params.AuditReport.Category, (int)query.Category, DbType.Int32);
            var years = await dapperHandler.QueryAsync<AuditReportYearResult>(StoredProcedure.AuditReportYearly, parameters, CommandType.StoredProcedure);
            return [.. years];
        }

        #endregion GET Methods
    }
}
