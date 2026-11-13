namespace CatholicConnect.Parish.Application.Contracts.Confirmation
{
    /// <summary>
    /// Business operations of the confirmation register of the signed-in user's parish (menu feature "Confirmation").
    /// </summary>
    public interface IConfirmationService
    {
        /// <summary>
        /// Returns one page of the confirmation register.
        /// </summary>
        /// <param name="query">The paging, search, sort and date range.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetConfirmationListAsync(SacramentQueryDTO query);

        /// <summary>
        /// Returns one confirmation entry.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing the entry.</returns>
        Task<ResultArgs> GetConfirmationByIdAsync(int id);

        /// <summary>
        /// Returns the defaults of the confirmation form.
        /// </summary>
        /// <returns>ResultArgs containing the defaults.</returns>
        Task<ResultArgs> GetOptionsAsync();

        /// <summary>
        /// Returns the data of a confirmation certificate with the parish header and logo.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing the certificate data.</returns>
        Task<ResultArgs> GetCertificateAsync(int id);

        /// <summary>
        /// Adds a confirmation entry.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddConfirmationAsync(ConfirmationDTO input);

        /// <summary>
        /// Updates a confirmation entry.
        /// </summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateConfirmationAsync(ConfirmationUpdateDTO input);

        /// <summary>
        /// Deletes a confirmation entry.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteConfirmationAsync(int id);
    }
}
