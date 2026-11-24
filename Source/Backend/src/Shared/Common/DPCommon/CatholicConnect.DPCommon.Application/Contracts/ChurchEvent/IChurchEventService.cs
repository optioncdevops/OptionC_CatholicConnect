namespace CatholicConnect.DPCommon.Application.Contracts.ChurchEvent
{
    /// <summary>
    /// Business operations of the Events feature shared by the Diocese and Parish portals. The portal and the scope come from UserContextData (a Parish portal user has a
    /// parish, a Diocese portal user has none); every method takes the calling portal, fixed by its controller: a token of the other portal is refused (Forbidden), and the
    /// caller's Read/Write right is read on that portal's Events feature.
    /// </summary>
    public interface IChurchEventService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the events the caller may see.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing a PagedResult of ChurchEventListResult.</returns>
        Task<ResultArgs> GetListAsync(ChurchEventPortal portal, ChurchEventQueryDTO query);

        /// <summary>
        /// Returns one event the caller may see with its parishes, roles, files and related events.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing a ChurchEventDetailResult.</returns>
        Task<ResultArgs> GetByIdAsync(ChurchEventPortal portal, int id);

        /// <summary>
        /// Returns the categories, the roles and (Diocese portal) the parishes the form offers.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <returns>ResultArgs containing a ChurchEventOptionsResult.</returns>
        Task<ResultArgs> GetOptionsAsync(ChurchEventPortal portal);

        /// <summary>
        /// Returns the occurrences of the visible published events inside a date range.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="query">The range and the category.</param>
        /// <returns>ResultArgs containing a list of ChurchEventOccurrenceResult.</returns>
        Task<ResultArgs> GetCalendarAsync(ChurchEventPortal portal, ChurchEventCalendarQueryDTO query);

        /// <summary>
        /// Returns the banner of an event the caller may see as an image file.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="eventId">The event.</param>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        Task<ResultArgs> GetBannerAsync(ChurchEventPortal portal, int eventId);

        /// <summary>
        /// Returns a gallery image or the flyer of an event the caller may see.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="eventId">The event.</param>
        /// <param name="fileId">The file.</param>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        Task<ResultArgs> GetFileAsync(ChurchEventPortal portal, int eventId, int fileId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an event in the caller's scope.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddAsync(ChurchEventPortal portal, ChurchEventDTO input);

        /// <summary>
        /// Stores the banner of an editable event, replacing the previous one.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The event and the image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UploadBannerAsync(ChurchEventPortal portal, ChurchEventBannerUploadDTO input);

        /// <summary>
        /// Stores a gallery image or the flyer of an editable event (a new flyer replaces the previous one).
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The event, the kind and the file.</param>
        /// <returns>ResultArgs with the outcome and the new file identifier.</returns>
        Task<ResultArgs> UploadFileAsync(ChurchEventPortal portal, ChurchEventFileUploadDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an event of the caller's scope.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(ChurchEventPortal portal, ChurchEventUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an event of the caller's scope.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(ChurchEventPortal portal, int id);

        /// <summary>
        /// Removes the banner of an editable event.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="eventId">The event.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RemoveBannerAsync(ChurchEventPortal portal, int eventId);

        /// <summary>
        /// Removes a gallery image or the flyer of an editable event.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="eventId">The event.</param>
        /// <param name="fileId">The file.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteFileAsync(ChurchEventPortal portal, int eventId, int fileId);

        #endregion DELETE Methods
    }
}
