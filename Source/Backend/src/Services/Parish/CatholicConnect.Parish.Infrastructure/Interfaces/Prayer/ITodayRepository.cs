namespace CatholicConnect.Parish.Infrastructure.Interfaces.Prayer
{
    /// <summary>
    /// Data access contract of the Today tab of the Parish microservice (Parish.usp_PrayerToday_Get). The parish and the user are the token's.
    /// </summary>
    public interface ITodayRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the Today tab.
        /// </summary>
        /// <returns>The liturgical day, the candles, the caller's novena and the Angelus.</returns>
        Task<TodayResult> GetTodayAsync();

        #endregion GET Methods
    }
}
