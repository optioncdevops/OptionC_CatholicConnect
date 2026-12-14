namespace CatholicConnect.Parish.Infrastructure.Repositories.Prayer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IReadingRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Reading_Get and Parish.usp_Reading_SaveFeed through IDapperHandler with the parish of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class ReadingRepository(IDapperHandler dapperHandler, UserContextData userContext): IReadingRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the Mass readings of today.
        /// </summary>
        /// <remarks>
        /// Purpose: The readings and the Gospel card of the Bible readings tab.
        /// Request Flow: IReadingService.GetTodayAsync() -> IReadingRepository.GetTodayAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure takes no date, so it answers for the server's UTC date.
        /// Repository Interaction: Runs StoredProcedure.ReadingGet through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A TodayReadingsResult.
        /// </remarks>
        /// <returns>The day, the USCCB link and the readings.</returns>
        public async Task<TodayReadingsResult> GetTodayAsync()
        {
            return await GetByDateAsync(new ReadingQueryDTO());
        }

        /// <summary>
        /// Reads the Mass readings of a date.
        /// </summary>
        /// <remarks>
        /// Purpose: The readings card and the full readings page.
        /// Request Flow: IReadingService.GetByDateAsync() -> IReadingRepository.GetByDateAsync() -> SQL Server.
        /// Validation Details: The date was checked by the validator.
        /// Business Logic: The procedure returns the day (date, USCCB link, title, translation), then the readings by kind; a reading the parish entered replaces the church-wide one of the same kind.
        /// Repository Interaction: Runs StoredProcedure.ReadingGet through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A TodayReadingsResult.
        /// </remarks>
        /// <param name="query">The date (yyyy-MM-dd; null or empty means today).</param>
        /// <returns>The day, the USCCB link and the readings.</returns>
        public async Task<TodayReadingsResult> GetByDateAsync(ReadingQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Reading.ReadingDate, string.IsNullOrWhiteSpace(query.Date) ? null : query.Date, DbType.Date);
            var day = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReadingGet, parameters, async grid =>
            {
                var header = await grid.ReadSingleAsync<ReadingHeaderRow>();
                return new TodayReadingsResult { ReadingDate = header.ReadingDate, SourceUrl = header.SourceUrl, Title = header.Title, Translation = header.Translation, Readings = [.. await grid.ReadAsync<ReadingResult>()] };
            }, CommandType.StoredProcedure);
            return day;
        }

        /// <summary>
        /// Tells whether the church-wide readings of a date were already copied from the USCCB page.
        /// </summary>
        /// <remarks>
        /// Purpose: Lets the reading sync skip a day it already has.
        /// Request Flow: IReadingService.SyncAsync() -> IReadingRepository.HasFeedDayAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Looks for a row of Parish.MassReadingDay.
        /// Repository Interaction: Runs QueryText.ReadingDayExists through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: True when the day exists.
        /// </remarks>
        /// <param name="date">The date as yyyy-MM-dd.</param>
        /// <returns>True when the day was copied.</returns>
        public async Task<bool> HasFeedDayAsync(string date)
        {
            return await dapperHandler.ExecuteScalarAsync<int>(QueryText.ReadingDayExists, new { ReadingDate = date }, CommandType.Text) == 1;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves one day copied from the USCCB page.
        /// </summary>
        /// <remarks>
        /// Purpose: The reading sync stores the full text of a day.
        /// Request Flow: IReadingService.SyncAsync() -> IReadingRepository.SaveFeedAsync() -> SQL Server.
        /// Validation Details: The feed reader checked the page; the procedure never overwrites a text that is already there.
        /// Business Logic: The sections go to the procedure as one JSON array; the procedure fills, adds and writes the day row in one transaction.
        /// Repository Interaction: Runs StoredProcedure.ReadingSaveFeed through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The number of reading rows written.
        /// </remarks>
        /// <param name="feed">The day with its sections.</param>
        /// <returns>The number of reading rows written.</returns>
        public async Task<int> SaveFeedAsync(ReadingFeedDTO feed)
        {
            ArgumentNullException.ThrowIfNull(feed);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Reading.ReadingDate, feed.Date, DbType.Date);
            parameters.Add(Params.Reading.Title, feed.Title, DbType.String);
            parameters.Add(Params.Reading.Translation, feed.Translation, DbType.String);
            parameters.Add(Params.Reading.SourceUrl, feed.SourceUrl, DbType.String);
            parameters.Add(Params.Reading.SectionsJson, JsonSerializer.Serialize(feed.Sections), DbType.String);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ReadingSaveFeed, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods
    }
}
