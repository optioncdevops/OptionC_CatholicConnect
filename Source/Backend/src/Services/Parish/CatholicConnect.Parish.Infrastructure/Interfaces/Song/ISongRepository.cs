namespace CatholicConnect.Parish.Infrastructure.Interfaces.Song
{
    /// <summary>
    /// Data access of the song library (Parish.usp_Song_Manage) for the signed-in user's parish.
    /// </summary>
    public interface ISongRepository
    {
        /// <summary>Reads one page of the songs.</summary>
        /// <param name="query">The paging, search, sort values and the category.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<SongListResult>> GetListAsync(SongQueryDTO query);

        /// <summary>Reads one song with its category name.</summary>
        /// <param name="id">The song identifier.</param>
        /// <returns>The song, or null.</returns>
        Task<SongResult?> GetByIdAsync(int id);

        /// <summary>Reads the song categories of the parish.</summary>
        /// <returns>The categories by name.</returns>
        Task<List<LookupResult>> GetCategoriesAsync();

        /// <summary>Adds a song.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        Task<WorshipContentSaveResult> AddAsync(SongDTO input);

        /// <summary>Adds a song category.</summary>
        /// <param name="input">The category name.</param>
        /// <returns>The outcome.</returns>
        Task<WorshipContentSaveResult> AddCategoryAsync(SongCategoryDTO input);

        /// <summary>Updates a song.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        Task<WorshipContentSaveResult> UpdateAsync(SongUpdateDTO input);

        /// <summary>Deletes (soft delete) a song.</summary>
        /// <param name="id">The song identifier.</param>
        /// <returns>The outcome.</returns>
        Task<WorshipContentSaveResult> DeleteAsync(int id);
    }
}
