namespace CatholicConnect.Parish.Application.Contracts.Prayer
{
    /// <summary>
    /// Business contract of the Today tab of the Parish microservice (Prayer page, feature 131).
    /// </summary>
    public interface ITodayService
    {
        #region GET Methods

        /// <summary>
        /// Returns the Today tab.
        /// </summary>
        /// <returns>A ResultArgs holding a TodayResult.</returns>
        Task<ResultArgs> GetTodayAsync();

        #endregion GET Methods
    }
}
