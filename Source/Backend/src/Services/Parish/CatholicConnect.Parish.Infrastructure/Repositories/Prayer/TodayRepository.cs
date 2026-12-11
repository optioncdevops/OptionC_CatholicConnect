namespace CatholicConnect.Parish.Infrastructure.Repositories.Prayer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ITodayRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_PrayerToday_Get through IDapperHandler with the parish and the user of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class TodayRepository(IDapperHandler dapperHandler, UserContextData userContext): ITodayRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the Today tab.
        /// </summary>
        /// <remarks>
        /// Purpose: The hero card, the tiles and the prayer of the day of the Today tab.
        /// Request Flow: ITodayService.GetTodayAsync() -> ITodayRepository.GetTodayAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure returns six result sets (the date, the liturgical day, the candles, the caller's novena in progress, the Angelus, the saint of the day); they are merged into one TodayResult here.
        /// Repository Interaction: Runs StoredProcedure.PrayerTodayGet through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A TodayResult.
        /// </remarks>
        /// <returns>The liturgical day, the candles, the caller's novena and the Angelus.</returns>
        public async Task<TodayResult> GetTodayAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            var today = await dapperHandler.QueryMultipleAsync(StoredProcedure.PrayerTodayGet, parameters, async grid =>
            {
                var header = await grid.ReadSingleAsync<TodayHeaderRow>();
                var day = (await grid.ReadAsync<LiturgicalDayResult>()).FirstOrDefault();
                var candles = await grid.ReadSingleAsync<TodayCandleRow>();
                var novena = (await grid.ReadAsync<TodayNovenaResult>()).FirstOrDefault();
                var angelus = (await grid.ReadAsync<DailyPrayerResult>()).FirstOrDefault();
                var saint = (await grid.ReadAsync<SaintOfDayResult>()).FirstOrDefault();
                return new TodayResult { TodayDate = header.TodayDate, LiturgicalDay = day, BurningCandleCount = candles.BurningCandleCount, MyCandleExpiresAt = candles.MyCandleExpiresAt, Novena = novena, Angelus = angelus, Saint = saint };
            }, CommandType.StoredProcedure);
            return today;
        }

        #endregion GET Methods
    }
}
