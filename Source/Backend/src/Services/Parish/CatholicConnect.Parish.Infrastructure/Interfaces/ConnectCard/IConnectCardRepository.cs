namespace CatholicConnect.Parish.Infrastructure.Interfaces.ConnectCard
{
    /// <summary>
    /// Data access of the connect cards (Parish.usp_ConnectCard_Manage) for the signed-in user's parish, user and role.
    /// </summary>
    public interface IConnectCardRepository
    {
        #region GET Methods

        /// <summary>Reads one card the caller may see with its audience and gallery images.</summary>
        /// <param name="id">The card identifier.</param>
        /// <returns>The card, or null.</returns>
        Task<ConnectCardResult?> GetByIdAsync(int id);

        /// <summary>Reads one page of the cards the caller may see.</summary>
        /// <param name="query">The paging, search, sort values and the optional card type.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<ConnectCardListResult>> GetListAsync(ConnectCardQueryDTO query);

        /// <summary>Reads the card types and the roles a parish card may be shown to.</summary>
        /// <returns>The lists of the form.</returns>
        Task<ConnectCardOptionsResult> GetOptionsAsync();

        /// <summary>Reads the file names of one gallery image of a card the caller may see.</summary>
        /// <param name="cardId">The card.</param>
        /// <param name="imageId">The image.</param>
        /// <returns>The file names, or null.</returns>
        Task<ConnectCardFileResult?> GetImageFileAsync(int cardId, int imageId);

        /// <summary>Reads the file names of the background of a card the caller may see.</summary>
        /// <param name="id">The card identifier.</param>
        /// <returns>The file names, or null.</returns>
        Task<ConnectCardFileResult?> GetBackgroundFileAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>Adds a card written by the caller, with its stored background when one was sent.</summary>
        /// <param name="input">The form.</param>
        /// <param name="background">The stored background, or null.</param>
        /// <returns>The outcome.</returns>
        Task<ConnectCardSaveResult> AddAsync(ConnectCardDTO input, ConnectCardFileDTO? background);

        /// <summary>Records a stored image of a Gallery Card of the caller.</summary>
        /// <param name="input">The card, the file names and the size.</param>
        /// <returns>The outcome.</returns>
        Task<ConnectCardOutcomeResult> AddImageAsync(ConnectCardImageSaveDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>Updates a card of the caller, and replaces or removes its background.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <param name="background">The new stored background, or null to keep (or remove) the current one.</param>
        /// <returns>The outcome and the replaced background.</returns>
        Task<ConnectCardSaveResult> UpdateAsync(ConnectCardUpdateDTO input, ConnectCardFileDTO? background);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>Deletes (soft delete) a card of the caller; its files are kept with the row.</summary>
        /// <param name="id">The card identifier.</param>
        /// <returns>The outcome.</returns>
        Task<ConnectCardOutcomeResult> DeleteAsync(int id);

        /// <summary>Removes an image of a Gallery Card of the caller.</summary>
        /// <param name="cardId">The card.</param>
        /// <param name="imageId">The image.</param>
        /// <returns>The outcome and the stored file name.</returns>
        Task<ConnectCardImageDeleteResult> RemoveImageAsync(int cardId, int imageId);

        #endregion DELETE Methods
    }
}
