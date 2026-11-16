namespace CatholicConnect.Parish.Application.Contracts.ConnectCard
{
    /// <summary>
    /// Business operations of the connect cards of the parish (decision P58): the list and one card the caller may see, the form lists, the background and the
    /// gallery images served from the service file root, and the add, update and delete of a card and of its gallery images by its author.
    /// </summary>
    public interface IConnectCardService
    {
        #region GET Methods

        /// <summary>Returns one page of the cards the caller may see.</summary>
        /// <param name="query">The paging, search, sort values and the optional card type.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetConnectCardsAsync(ConnectCardQueryDTO query);

        /// <summary>Returns one card the caller may see with its audience and gallery images.</summary>
        /// <param name="id">The card identifier.</param>
        /// <returns>ResultArgs containing the card.</returns>
        Task<ResultArgs> GetConnectCardAsync(int id);

        /// <summary>Returns the card types and the roles a parish card may be shown to.</summary>
        /// <returns>ResultArgs containing the lists of the form.</returns>
        Task<ResultArgs> GetOptionsAsync();

        /// <summary>Returns the background image of a card the caller may see.</summary>
        /// <param name="id">The card identifier.</param>
        /// <returns>ResultArgs containing the image.</returns>
        Task<ResultArgs> GetBackgroundAsync(int id);

        /// <summary>Returns one gallery image of a card the caller may see.</summary>
        /// <param name="cardId">The card.</param>
        /// <param name="imageId">The image.</param>
        /// <returns>ResultArgs containing the image.</returns>
        Task<ResultArgs> GetImageAsync(int cardId, int imageId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>Stores the background when one is uploaded and adds a card written by the caller.</summary>
        /// <param name="input">The form with the optional background.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddConnectCardAsync(ConnectCardDTO input);

        /// <summary>Stores an uploaded image and adds it to a Gallery Card of the caller.</summary>
        /// <param name="input">The card and the image.</param>
        /// <returns>ResultArgs with the outcome and the new image identifier.</returns>
        Task<ResultArgs> AddImageAsync(ConnectCardImageDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>Updates a card of the caller, and replaces or removes its background.</summary>
        /// <param name="input">The form with the identifier and the optional background.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateConnectCardAsync(ConnectCardUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>Deletes a card of the caller; its files are kept with the row.</summary>
        /// <param name="id">The card identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteConnectCardAsync(int id);

        /// <summary>Removes an image of a Gallery Card of the caller and its file.</summary>
        /// <param name="cardId">The card.</param>
        /// <param name="imageId">The image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RemoveImageAsync(int cardId, int imageId);

        #endregion DELETE Methods
    }
}
