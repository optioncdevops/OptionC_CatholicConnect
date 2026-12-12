namespace CatholicConnect.Parish.Application.Contracts.Prayer
{
    /// <summary>
    /// Business contract of the adoration hours of the Parish microservice (Prayer page, feature 131).
    /// </summary>
    public interface IAdorationService
    {
        #region GET Methods

        /// <summary>
        /// Returns a day of adoration with its hours.
        /// </summary>
        /// <param name="query">The day, or none.</param>
        /// <returns>A ResultArgs holding an AdorationResult.</returns>
        Task<ResultArgs> GetAdorationAsync(AdorationQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs the caller up for an hour.
        /// </summary>
        /// <param name="input">The hour.</param>
        /// <returns>A ResultArgs with 201, 404 or 409.</returns>
        Task<ResultArgs> SignUpAsync(AdorationDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Cancels the caller's sign-up for an hour.
        /// </summary>
        /// <param name="id">The adoration hour identifier.</param>
        /// <returns>A ResultArgs with 200 or 404.</returns>
        Task<ResultArgs> CancelAsync(int id);

        #endregion DELETE Methods
    }
}
