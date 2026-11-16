namespace CatholicConnect.Parish.Infrastructure.Interfaces.Eucharist
{
    /// <summary>
    /// Data access of the holy eucharist register of the signed-in user's parish (Parish.usp_Eucharist_Manage); the parish and the caller come from UserContextData.
    /// </summary>
    public interface IEucharistRepository
    {
        /// <summary>
        /// Reads one page of the holy eucharist register.
        /// </summary>
        /// <param name="query">The paging, search, sort and date range.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<EucharistListResult>> GetEucharistListAsync(SacramentQueryDTO query);

        /// <summary>
        /// Reads one holy eucharist entry.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The entry, or null when it is not of the parish (or not of the caller's family for role 10).</returns>
        Task<EucharistResult?> GetEucharistByIdAsync(int id);

        /// <summary>
        /// Reads the defaults of the holy eucharist form.
        /// </summary>
        /// <returns>The code setting, the prefix, the parish name and the pastor name.</returns>
        Task<SacramentOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Reads the data of a holy eucharist certificate.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The entry and the parish header, or null when the entry is not readable.</returns>
        Task<SacramentCertificateResult<EucharistResult>?> GetCertificateAsync(int id);

        /// <summary>
        /// Adds a holy eucharist entry.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<SacramentSaveResult> AddEucharistAsync(EucharistDTO input);

        /// <summary>
        /// Updates a holy eucharist entry.
        /// </summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome of the update.</returns>
        Task<SacramentSaveResult> UpdateEucharistAsync(EucharistUpdateDTO input);

        /// <summary>
        /// Deletes (soft delete) a holy eucharist entry.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<SacramentSaveResult> DeleteEucharistAsync(int id);
    }
}
