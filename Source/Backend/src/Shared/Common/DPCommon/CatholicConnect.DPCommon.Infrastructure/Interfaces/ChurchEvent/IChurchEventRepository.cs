namespace CatholicConnect.DPCommon.Infrastructure.Interfaces.ChurchEvent
{
    /// <summary>
    /// Data access of the Events feature shared by the Diocese and Parish portals (dbo.usp_ChurchEvent_Manage, script 161). The diocese, the parish (none for a Diocese portal
    /// user) and the caller come from UserContextData; canManage is the caller's Read/Write right on the Events feature, read by the service through GetAccessRightAsync.
    /// </summary>
    public interface IChurchEventRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the right of the signed-in user to the Events feature of the calling portal (Diocese.usp_ModuleRight_GetAccess and feature 60 for the Diocese portal,
        /// Parish.usp_ModuleRight_GetAccess and feature 115 for the Parish portal), chosen by the portal and never by the token.
        /// </summary>
        /// <param name="portal">The calling portal.</param>
        /// <returns>1 Read/Write, 2 Read Only, 0 Deny.</returns>
        Task<int> GetAccessRightAsync(ChurchEventPortal portal);

        /// <summary>
        /// Reads one page of the events the caller may see, and the total count.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Events feature.</param>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<ChurchEventListResult>> GetListAsync(bool canManage, ChurchEventQueryDTO query);

        /// <summary>
        /// Reads one event the caller may see with its parishes, roles, files and related events.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Events feature.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The event, or null when it is not visible.</returns>
        Task<ChurchEventDetailResult?> GetByIdAsync(bool canManage, int id);

        /// <summary>
        /// Reads the categories, the roles and (Diocese portal) the parishes the form offers.
        /// </summary>
        /// <returns>The options.</returns>
        Task<ChurchEventOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Reads the occurrences of the visible published events inside a date range.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Events feature.</param>
        /// <param name="query">The range and the category.</param>
        /// <returns>The occurrences in calendar order.</returns>
        Task<List<ChurchEventOccurrenceResult>> GetCalendarAsync(bool canManage, ChurchEventCalendarQueryDTO query);

        /// <summary>
        /// Reads a stored file (or, with no file, the banner) of an event the caller may see.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Events feature.</param>
        /// <param name="eventId">The event.</param>
        /// <param name="fileId">The file, or null for the banner.</param>
        /// <returns>The stored file, or null.</returns>
        Task<ChurchEventStoredFileResult?> GetStoredFileAsync(bool canManage, int eventId, int? fileId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an event in the caller's scope with its parishes and roles.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Events feature.</param>
        /// <param name="input">The form (the description already sanitized).</param>
        /// <returns>The outcome: the new identifier, or a ChurchEventSaveStatus.</returns>
        Task<ChurchEventSaveResult> AddAsync(bool canManage, ChurchEventDTO input);

        /// <summary>
        /// Records a stored gallery image or flyer of an editable event; a flyer replaces the previous one.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Events feature.</param>
        /// <param name="input">The stored file.</param>
        /// <returns>The outcome: the new file identifier or a ChurchEventSaveStatus, and the replaced flyer the service deletes.</returns>
        Task<ChurchEventFileReplaceResult> AddFileAsync(bool canManage, ChurchEventFileStoreDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an event of the caller's scope and replaces its parishes and roles.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Events feature.</param>
        /// <param name="input">The form with the identifier (the description already sanitized).</param>
        /// <returns>The outcome: a ChurchEventSaveStatus.</returns>
        Task<ChurchEventSaveResult> UpdateAsync(bool canManage, ChurchEventUpdateDTO input);

        /// <summary>
        /// Sets or removes the banner of an editable event.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Events feature.</param>
        /// <param name="input">The event and the stored banner; null names remove it (only EventId, OriginalName and StoredName are read).</param>
        /// <returns>The outcome with the replaced or removed banner the service deletes.</returns>
        Task<ChurchEventFileReplaceResult> SetBannerAsync(bool canManage, ChurchEventFileStoreDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) an event of the caller's scope; its files stay.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Events feature.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome: a ChurchEventSaveStatus.</returns>
        Task<ChurchEventSaveResult> DeleteAsync(bool canManage, int id);

        /// <summary>
        /// Removes a gallery image or the flyer of an editable event.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Events feature.</param>
        /// <param name="eventId">The event.</param>
        /// <param name="fileId">The file.</param>
        /// <returns>The outcome with the stored file the service deletes.</returns>
        Task<ChurchEventFileRemoveResult> RemoveFileAsync(bool canManage, int eventId, int fileId);

        #endregion DELETE Methods
    }
}
