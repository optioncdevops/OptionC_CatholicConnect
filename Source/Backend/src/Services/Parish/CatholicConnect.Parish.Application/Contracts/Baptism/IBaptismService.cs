namespace CatholicConnect.Parish.Application.Contracts.Baptism
{
    /// <summary>
    /// Business operations of the baptism register of the signed-in user's parish (menu feature "Baptism").
    /// </summary>
    public interface IBaptismService
    {
        /// <summary>
        /// Returns one page of the baptism register.
        /// </summary>
        /// <param name="query">The paging, search, sort and date range.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetBaptismListAsync(SacramentQueryDTO query);

        /// <summary>
        /// Returns one baptism entry.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing the entry.</returns>
        Task<ResultArgs> GetBaptismByIdAsync(int id);

        /// <summary>
        /// Returns the defaults of the baptism form.
        /// </summary>
        /// <returns>ResultArgs containing the defaults.</returns>
        Task<ResultArgs> GetOptionsAsync();

        /// <summary>
        /// Returns the data of a baptism certificate with the parish header and logo.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing the certificate data.</returns>
        Task<ResultArgs> GetCertificateAsync(int id);

        /// <summary>
        /// Adds a baptism entry.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddBaptismAsync(BaptismDTO input);

        /// <summary>
        /// Updates a baptism entry.
        /// </summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateBaptismAsync(BaptismUpdateDTO input);

        /// <summary>
        /// Deletes a baptism entry.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteBaptismAsync(int id);
    }
}
