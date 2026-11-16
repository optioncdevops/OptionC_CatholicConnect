namespace CatholicConnect.Parish.Infrastructure.Interfaces.Matrimony
{
    /// <summary>
    /// Data access of the matrimony register of the signed-in user's parish (Parish.usp_Matrimony_Manage); the parish and the caller come from UserContextData.
    /// </summary>
    public interface IMatrimonyRepository
    {
        /// <summary>
        /// Reads one page of the matrimony register.
        /// </summary>
        /// <param name="query">The paging, search, sort and date range.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MatrimonyListResult>> GetMatrimonyListAsync(SacramentQueryDTO query);

        /// <summary>
        /// Reads one matrimony entry.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The entry, or null when it is not of the parish (or with neither spouse of the caller's family for role 10).</returns>
        Task<MatrimonyResult?> GetMatrimonyByIdAsync(int id);

        /// <summary>
        /// Reads the defaults of the matrimony form.
        /// </summary>
        /// <returns>The code setting, the prefix, the parish name and the pastor name.</returns>
        Task<SacramentOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Reads the data of a matrimony certificate.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The entry and the parish header, or null when the entry is not readable.</returns>
        Task<SacramentCertificateResult<MatrimonyResult>?> GetCertificateAsync(int id);

        /// <summary>
        /// Adds a matrimony entry.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<SacramentSaveResult> AddMatrimonyAsync(MatrimonyDTO input);

        /// <summary>
        /// Updates a matrimony entry.
        /// </summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome of the update.</returns>
        Task<SacramentSaveResult> UpdateMatrimonyAsync(MatrimonyUpdateDTO input);

        /// <summary>
        /// Deletes (soft delete) a matrimony entry.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<SacramentSaveResult> DeleteMatrimonyAsync(int id);
    }
}
