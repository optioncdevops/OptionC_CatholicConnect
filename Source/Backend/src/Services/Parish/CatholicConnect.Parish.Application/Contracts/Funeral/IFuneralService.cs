namespace CatholicConnect.Parish.Application.Contracts.Funeral
{
    /// <summary>
    /// Business operations of the funeral register of the signed-in user's parish (menu feature "Funeral").
    /// </summary>
    public interface IFuneralService
    {
        /// <summary>
        /// Returns one page of the funeral register.
        /// </summary>
        /// <param name="query">The paging, search, sort and date range.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetFuneralListAsync(SacramentQueryDTO query);

        /// <summary>
        /// Returns one funeral entry.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing the entry.</returns>
        Task<ResultArgs> GetFuneralByIdAsync(int id);

        /// <summary>
        /// Returns the defaults of the funeral form.
        /// </summary>
        /// <returns>ResultArgs containing the defaults.</returns>
        Task<ResultArgs> GetOptionsAsync();

        /// <summary>
        /// Returns the data of a funeral certificate with the parish header and logo.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing the certificate data.</returns>
        Task<ResultArgs> GetCertificateAsync(int id);

        /// <summary>
        /// Adds a funeral entry.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddFuneralAsync(FuneralDTO input);

        /// <summary>
        /// Updates a funeral entry.
        /// </summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateFuneralAsync(FuneralUpdateDTO input);

        /// <summary>
        /// Deletes a funeral entry.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteFuneralAsync(int id);
    }
}
