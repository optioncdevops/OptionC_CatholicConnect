namespace CatholicConnect.DPCommon.Application.Contracts.News
{
    /// <summary>
    /// Business operations of the News feature shared by the Diocese and Parish portals. The portal and the scope come from UserContextData (a Parish portal user has a
    /// parish, a Diocese portal user has none); every method takes the calling portal, fixed by its controller: a token of the other portal is refused (Forbidden), and the
    /// caller's Read/Write right is read on that portal's News feature.
    /// </summary>
    public interface INewsService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the items the caller may see.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing a PagedResult of NewsListResult.</returns>
        Task<ResultArgs> GetListAsync(NewsPortal portal, NewsQueryDTO query);

        /// <summary>
        /// Returns one item the caller may see with its parishes, roles, tags and files.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing a NewsDetailResult.</returns>
        Task<ResultArgs> GetByIdAsync(NewsPortal portal, int id);

        /// <summary>
        /// Returns the categories, the roles and (Diocese portal) the parishes the form offers.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <returns>ResultArgs containing a NewsOptionsResult.</returns>
        Task<ResultArgs> GetOptionsAsync(NewsPortal portal);

        /// <summary>
        /// Returns the banner of an item the caller may see as an image file.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="newsId">The item.</param>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        Task<ResultArgs> GetBannerAsync(NewsPortal portal, int newsId);

        /// <summary>
        /// Returns a gallery image or attachment of an item the caller may see.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="newsId">The item.</param>
        /// <param name="fileId">The file.</param>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        Task<ResultArgs> GetFileAsync(NewsPortal portal, int newsId, int fileId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an item in the caller's scope.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddAsync(NewsPortal portal, NewsDTO input);

        /// <summary>
        /// Stores the banner of an editable item, replacing the previous one.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The item and the image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UploadBannerAsync(NewsPortal portal, NewsBannerUploadDTO input);

        /// <summary>
        /// Stores a gallery image or attachment of an editable item.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The item, the kind and the file.</param>
        /// <returns>ResultArgs with the outcome and the new file identifier.</returns>
        Task<ResultArgs> UploadFileAsync(NewsPortal portal, NewsFileUploadDTO input);

        /// <summary>
        /// Converts a finished, published event of the caller's scope into a draft news item of the scope (its banner, gallery images and flyer copied), or answers the
        /// news item made from the event earlier.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The event and the news category.</param>
        /// <returns>ResultArgs with the outcome and the news item identifier.</returns>
        Task<ResultArgs> ConvertEventAsync(NewsPortal portal, NewsConvertEventDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an item of the caller's scope.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(NewsPortal portal, NewsUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an item of the caller's scope.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(NewsPortal portal, int id);

        /// <summary>
        /// Removes the banner of an editable item.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="newsId">The item.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RemoveBannerAsync(NewsPortal portal, int newsId);

        /// <summary>
        /// Removes a gallery image or attachment of an editable item.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="newsId">The item.</param>
        /// <param name="fileId">The file.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteFileAsync(NewsPortal portal, int newsId, int fileId);

        #endregion DELETE Methods
    }
}
