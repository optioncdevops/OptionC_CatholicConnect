namespace CatholicConnect.Parish.Infrastructure.Interfaces.Funeral
{
    /// <summary>
    /// Data access of the funeral register of the signed-in user's parish (Parish.usp_Funeral_Manage); the parish and the caller come from UserContextData.
    /// </summary>
    public interface IFuneralRepository
    {
        /// <summary>
        /// Reads one page of the funeral register.
        /// </summary>
        /// <param name="query">The paging, search, sort and date range.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<FuneralListResult>> GetFuneralListAsync(SacramentQueryDTO query);

        /// <summary>
        /// Reads one funeral entry.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The entry, or null when it is not of the parish (or not of the caller's family for role 10).</returns>
        Task<FuneralResult?> GetFuneralByIdAsync(int id);

        /// <summary>
        /// Reads the defaults of the funeral form.
        /// </summary>
        /// <returns>The code setting, the prefix, the parish name and the pastor name.</returns>
        Task<SacramentOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Reads the data of a funeral certificate.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The entry and the parish header, or null when the entry is not readable.</returns>
        Task<SacramentCertificateResult<FuneralResult>?> GetCertificateAsync(int id);

        /// <summary>
        /// Adds a funeral entry.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<SacramentSaveResult> AddFuneralAsync(FuneralDTO input);

        /// <summary>
        /// Updates a funeral entry.
        /// </summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome of the update.</returns>
        Task<SacramentSaveResult> UpdateFuneralAsync(FuneralUpdateDTO input);

        /// <summary>
        /// Deletes (soft delete) a funeral entry.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<SacramentSaveResult> DeleteFuneralAsync(int id);
    }
}
