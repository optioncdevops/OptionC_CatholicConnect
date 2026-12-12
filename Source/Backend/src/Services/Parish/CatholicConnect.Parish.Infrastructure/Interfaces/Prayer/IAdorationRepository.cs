namespace CatholicConnect.Parish.Infrastructure.Interfaces.Prayer
{
    /// <summary>
    /// Data contract of the adoration hours of the Parish microservice.
    /// </summary>
    public interface IAdorationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads a day of adoration with its hours.
        /// </summary>
        /// <param name="query">The day, or none for the next day with hours.</param>
        /// <returns>The day and its hours.</returns>
        Task<AdorationResult> GetAdorationAsync(AdorationQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs the caller up for an hour.
        /// </summary>
        /// <param name="input">The hour.</param>
        /// <returns>1, 0 or -1 in Result.</returns>
        Task<AdorationSaveResult> SignUpAsync(AdorationDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Cancels the caller's sign-up for an hour.
        /// </summary>
        /// <param name="id">The adoration hour identifier.</param>
        /// <returns>1 or 0 in Result.</returns>
        Task<AdorationSaveResult> CancelAsync(int id);

        #endregion DELETE Methods
    }
}
