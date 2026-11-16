namespace CatholicConnect.Parish.Infrastructure.Repositories.LiturgyCalendar
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ILiturgyCalendarRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_LiturgyCalendar_Get through IDapperHandler; the readings are the Acutis portal's (P46), so nothing is scoped to the parish.
    /// </summary>
    public class LiturgyCalendarRepository(IDapperHandler dapperHandler): ILiturgyCalendarRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the live readings between two dates.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the month view of the Liturgy Calendar page.
        /// Request Flow: ILiturgyCalendarService.GetCalendarAsync() -> ILiturgyCalendarRepository.GetReadingsAsync() -> SQL Server.
        /// Validation Details: None; LiturgyCalendarQueryDTOValidator limited the span.
        /// Business Logic: The readings of ParishAcutis.LiturgyReading in the range, by date.
        /// Repository Interaction: Runs StoredProcedure.LiturgyCalendarGet through IDapperHandler.QueryAsync.
        /// Response Details: The readings.
        /// </remarks>
        /// <param name="query">The first and the last day.</param>
        /// <returns>The readings by date.</returns>
        public async Task<List<LiturgyReadingResult>> GetReadingsAsync(LiturgyCalendarQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.LiturgyCalendar.FromDate, query.FromDate, DbType.Date);
            parameters.Add(Params.LiturgyCalendar.ToDate, query.ToDate, DbType.Date);
            var readings = await dapperHandler.QueryAsync<LiturgyReadingResult>(StoredProcedure.LiturgyCalendarGet, parameters, CommandType.StoredProcedure);
            return [.. readings];
        }

        #endregion GET Methods
    }
}
