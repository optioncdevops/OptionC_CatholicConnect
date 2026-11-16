namespace CatholicConnect.Parish.Infrastructure.Interfaces.Anointing
{
    /// <summary>
    /// Data access of the anointing of the sick register of the signed-in user's parish (Parish.usp_AnointingOfTheSick_Manage); the parish and the caller come from UserContextData.
    /// </summary>
    public interface IAnointingRepository
    {
        /// <summary>
        /// Reads one page of the anointing of the sick register.
        /// </summary>
        /// <param name="query">The paging, search, sort and date range.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<AnointingListResult>> GetAnointingListAsync(SacramentQueryDTO query);

        /// <summary>
        /// Reads one anointing of the sick entry.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The entry, or null when it is not of the parish (or not of the caller's family for role 10).</returns>
        Task<AnointingResult?> GetAnointingByIdAsync(int id);

        /// <summary>
        /// Reads the defaults of the anointing of the sick form.
        /// </summary>
        /// <returns>The code setting, the prefix, the parish name and the pastor name.</returns>
        Task<SacramentOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Adds an anointing of the sick entry.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<SacramentSaveResult> AddAnointingAsync(AnointingDTO input);

        /// <summary>
        /// Updates an anointing of the sick entry.
        /// </summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome of the update.</returns>
        Task<SacramentSaveResult> UpdateAnointingAsync(AnointingUpdateDTO input);

        /// <summary>
        /// Deletes (soft delete) an anointing of the sick entry.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<SacramentSaveResult> DeleteAnointingAsync(int id);
    }
}
