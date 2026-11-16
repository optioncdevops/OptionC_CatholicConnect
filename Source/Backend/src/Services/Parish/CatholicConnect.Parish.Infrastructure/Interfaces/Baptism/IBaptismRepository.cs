namespace CatholicConnect.Parish.Infrastructure.Interfaces.Baptism
{
    /// <summary>
    /// Data access of the baptism register of the signed-in user's parish (Parish.usp_Baptism_Manage); the parish and the caller come from UserContextData.
    /// </summary>
    public interface IBaptismRepository
    {
        /// <summary>
        /// Reads one page of the baptism register.
        /// </summary>
        /// <param name="query">The paging, search, sort and date range.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<BaptismListResult>> GetBaptismListAsync(SacramentQueryDTO query);

        /// <summary>
        /// Reads one baptism entry.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The entry, or null when it is not of the parish (or not of the caller's family for role 10).</returns>
        Task<BaptismResult?> GetBaptismByIdAsync(int id);

        /// <summary>
        /// Reads the defaults of the baptism form.
        /// </summary>
        /// <returns>The code setting, the prefix, the parish name and the pastor name.</returns>
        Task<SacramentOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Reads the data of a baptism certificate.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The entry and the parish header, or null when the entry is not readable.</returns>
        Task<SacramentCertificateResult<BaptismResult>?> GetCertificateAsync(int id);

        /// <summary>
        /// Adds a baptism entry.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<SacramentSaveResult> AddBaptismAsync(BaptismDTO input);

        /// <summary>
        /// Updates a baptism entry.
        /// </summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome of the update.</returns>
        Task<SacramentSaveResult> UpdateBaptismAsync(BaptismUpdateDTO input);

        /// <summary>
        /// Deletes (soft delete) a baptism entry.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<SacramentSaveResult> DeleteBaptismAsync(int id);
    }
}
