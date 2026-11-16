namespace CatholicConnect.Parish.Application.Contracts.Matrimony
{
    /// <summary>
    /// Business operations of the matrimony register of the signed-in user's parish (menu feature "Matrimony").
    /// </summary>
    public interface IMatrimonyService
    {
        /// <summary>
        /// Returns one page of the matrimony register.
        /// </summary>
        /// <param name="query">The paging, search, sort and date range.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMatrimonyListAsync(SacramentQueryDTO query);

        /// <summary>
        /// Returns one matrimony entry.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing the entry.</returns>
        Task<ResultArgs> GetMatrimonyByIdAsync(int id);

        /// <summary>
        /// Returns the defaults of the matrimony form.
        /// </summary>
        /// <returns>ResultArgs containing the defaults.</returns>
        Task<ResultArgs> GetOptionsAsync();

        /// <summary>
        /// Returns the data of a matrimony certificate with the parish header and logo.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing the certificate data.</returns>
        Task<ResultArgs> GetCertificateAsync(int id);

        /// <summary>
        /// Adds a matrimony entry.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddMatrimonyAsync(MatrimonyDTO input);

        /// <summary>
        /// Updates a matrimony entry.
        /// </summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateMatrimonyAsync(MatrimonyUpdateDTO input);

        /// <summary>
        /// Deletes a matrimony entry.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteMatrimonyAsync(int id);
    }
}
