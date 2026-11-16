namespace CatholicConnect.Parish.Application.Contracts.Song
{
    /// <summary>
    /// Business operations of the song library of the signed-in user's parish.
    /// </summary>
    public interface ISongService
    {
        /// <summary>Returns one page of the songs.</summary>
        /// <param name="query">The paging, search, sort values and the category.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetSongsAsync(SongQueryDTO query);

        /// <summary>Returns one song.</summary>
        /// <param name="id">The song identifier.</param>
        /// <returns>ResultArgs containing the song.</returns>
        Task<ResultArgs> GetSongAsync(int id);

        /// <summary>Returns the song categories of the parish.</summary>
        /// <returns>ResultArgs containing the categories.</returns>
        Task<ResultArgs> GetOptionsAsync();

        /// <summary>Adds a song.</summary>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddSongAsync(SongDTO input);

        /// <summary>Adds a song category.</summary>
        /// <param name="input">The category name.</param>
        /// <returns>ResultArgs with the outcome and the new category identifier.</returns>
        Task<ResultArgs> AddCategoryAsync(SongCategoryDTO input);

        /// <summary>Updates a song.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateSongAsync(SongUpdateDTO input);

        /// <summary>Deletes a song.</summary>
        /// <param name="id">The song identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteSongAsync(int id);
    }
}
