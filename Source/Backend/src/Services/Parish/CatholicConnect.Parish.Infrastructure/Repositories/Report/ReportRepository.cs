namespace CatholicConnect.Parish.Infrastructure.Repositories.Report
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IReportRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Report_Header through IDapperHandler with the parish and the user of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class ReportRepository(IDapperHandler dapperHandler, UserContextData userContext): IReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the letterhead of the signed-in user's parish and the caller's name.
        /// </summary>
        /// <remarks>
        /// Purpose: The letterhead and the "Printed By" line of a printed or exported report.
        /// Request Flow: a report service Print or Export method -> IReportRepository.GetHeaderAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the parish and the user of the token; the logo file name is read here and the file by the service.
        /// Repository Interaction: Runs StoredProcedure.ReportHeader through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The letterhead, or null when the parish is gone.
        /// </remarks>
        /// <returns>The letterhead, or null.</returns>
        public async Task<ReportHeaderResult?> GetHeaderAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            var header = await dapperHandler.QueryFirstOrDefaultAsync<ReportHeaderResult>(StoredProcedure.ReportHeader, parameters, CommandType.StoredProcedure);
            return header;
        }

        #endregion GET Methods
    }
}
