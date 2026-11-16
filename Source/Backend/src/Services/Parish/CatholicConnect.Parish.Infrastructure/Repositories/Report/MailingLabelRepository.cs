namespace CatholicConnect.Parish.Infrastructure.Repositories.Report
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IMailingLabelRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Report_MailingLabel through IDapperHandler for the parish of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class MailingLabelRepository(IDapperHandler dapperHandler, UserContextData userContext): IMailingLabelRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the mailing labels of the signed-in user's parish for a target in a format.
        /// </summary>
        /// <remarks>
        /// Purpose: The Mailing Labels print page (feature 71).
        /// Request Flow: IMailingLabelService.GetMailingLabelsAsync() -> IMailingLabelRepository.GetMailingLabelsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran (known target and format, a family format for the families and members only).
        /// Business Logic: Passes the target, the format and maxRows; the procedure answers at most maxRows + 1 labels, so the service can refuse a larger set.
        /// Repository Interaction: Runs StoredProcedure.ReportMailingLabel through IDapperHandler.QueryAsync.
        /// Response Details: The labels, sorted by the name.
        /// </remarks>
        /// <param name="query">The target and the format.</param>
        /// <param name="maxRows">The most labels the caller accepts.</param>
        /// <returns>The labels.</returns>
        public async Task<List<MailingLabelResult>> GetMailingLabelsAsync(MailingLabelQueryDTO query, int maxRows)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Report.Target, (byte)query.Target, DbType.Byte);
            parameters.Add(Params.Report.Format, (byte)query.Format, DbType.Byte);
            parameters.Add(Params.Report.MaxRows, maxRows, DbType.Int32);
            var labels = await dapperHandler.QueryAsync<MailingLabelResult>(StoredProcedure.ReportMailingLabel, parameters, CommandType.StoredProcedure);
            return [.. labels];
        }

        #endregion GET Methods
    }
}
