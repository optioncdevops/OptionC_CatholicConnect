namespace CatholicConnect.Parish.Application.Contracts.Eucharist
{
    /// <summary>
    /// Business operations of the holy eucharist register of the signed-in user's parish (menu feature "Eucharist").
    /// </summary>
    public interface IEucharistService
    {
        /// <summary>
        /// Returns one page of the holy eucharist register.
        /// </summary>
        /// <param name="query">The paging, search, sort and date range.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetEucharistListAsync(SacramentQueryDTO query);

        /// <summary>
        /// Returns one holy eucharist entry.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing the entry.</returns>
        Task<ResultArgs> GetEucharistByIdAsync(int id);

        /// <summary>
        /// Returns the defaults of the holy eucharist form.
        /// </summary>
        /// <returns>ResultArgs containing the defaults.</returns>
        Task<ResultArgs> GetOptionsAsync();

        /// <summary>
        /// Returns the data of a holy eucharist certificate with the parish header and logo.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing the certificate data.</returns>
        Task<ResultArgs> GetCertificateAsync(int id);

        /// <summary>
        /// Adds a holy eucharist entry.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddEucharistAsync(EucharistDTO input);

        /// <summary>
        /// Updates a holy eucharist entry.
        /// </summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateEucharistAsync(EucharistUpdateDTO input);

        /// <summary>
        /// Deletes a holy eucharist entry.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteEucharistAsync(int id);
    }
}
