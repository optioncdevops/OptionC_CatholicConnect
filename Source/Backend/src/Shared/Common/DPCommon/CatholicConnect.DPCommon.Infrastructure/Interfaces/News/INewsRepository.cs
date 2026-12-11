namespace CatholicConnect.DPCommon.Infrastructure.Interfaces.News
{
    /// <summary>
    /// Data access of the News feature shared by the Diocese and Parish portals (dbo.usp_News_Manage, script 158). The diocese, the parish (none for a Diocese portal user)
    /// and the caller come from UserContextData; canManage is the caller's Read/Write right on the News feature, read by the service through GetAccessRightAsync.
    /// </summary>
    public interface INewsRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the right of the signed-in user to the News feature of the calling portal (Diocese.usp_ModuleRight_GetAccess and feature 59 for the Diocese portal,
        /// Parish.usp_ModuleRight_GetAccess and feature 114 for the Parish portal), chosen by the portal and never by the token.
        /// </summary>
        /// <param name="portal">The calling portal.</param>
        /// <returns>1 Read/Write, 2 Read Only, 0 Deny.</returns>
        Task<int> GetAccessRightAsync(NewsPortal portal);

        /// <summary>
        /// Reads one page of the items the caller may see, and the total count.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the News feature.</param>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<NewsListResult>> GetListAsync(bool canManage, NewsQueryDTO query);

        /// <summary>
        /// Reads one item the caller may see with its parishes, roles, tags and files.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the News feature.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The item, or null when it is not visible.</returns>
        Task<NewsDetailResult?> GetByIdAsync(bool canManage, int id);

        /// <summary>
        /// Reads the categories, the roles and (Diocese portal) the parishes the form offers.
        /// </summary>
        /// <returns>The options.</returns>
        Task<NewsOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Reads a stored file (or, with no file, the banner) of an item the caller may see.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the News feature.</param>
        /// <param name="newsId">The item.</param>
        /// <param name="fileId">The file, or null for the banner.</param>
        /// <returns>The stored file, or null.</returns>
        Task<NewsStoredFileResult?> GetStoredFileAsync(bool canManage, int newsId, int? fileId);

        /// <summary>
        /// Reads the right of the signed-in user to the Events feature of the calling portal (feature 60 for the Diocese portal, 115 for the Parish portal), which converting
        /// an event into a news item needs besides the News right.
        /// </summary>
        /// <param name="portal">The calling portal.</param>
        /// <returns>1 Read/Write, 2 Read Only, 0 Deny.</returns>
        Task<int> GetEventAccessRightAsync(NewsPortal portal);

        /// <summary>
        /// Reads the banner and the files of the event a converted news item of the caller's scope came from, for the service to copy into the News folder.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the News feature.</param>
        /// <param name="newsId">The converted news item.</param>
        /// <returns>The banner (kind 0) and the files, in order; empty when the item is not a converted item of the scope.</returns>
        Task<List<NewsSourceFileResult>> GetSourceFilesAsync(bool canManage, int newsId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an item in the caller's scope with its parishes, roles and tags.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the News feature.</param>
        /// <param name="input">The form (the description already sanitized).</param>
        /// <returns>The outcome: the new identifier, or a NewsSaveStatus.</returns>
        Task<NewsSaveResult> AddAsync(bool canManage, NewsDTO input);

        /// <summary>
        /// Records a stored gallery image or attachment of an editable item.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the News feature.</param>
        /// <param name="input">The stored file.</param>
        /// <returns>The outcome: the new file identifier, or a NewsSaveStatus.</returns>
        Task<NewsSaveResult> AddFileAsync(bool canManage, NewsFileStoreDTO input);

        /// <summary>
        /// Converts a finished, published event of the caller's scope into a draft news item of the scope, in one transaction, unless a live news item was already made from it.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the News feature.</param>
        /// <param name="input">The event and the news category.</param>
        /// <returns>The outcome: Result 1 with the new item, -9 with the existing item, or another NewsSaveStatus.</returns>
        Task<NewsConversionResult> ConvertEventAsync(bool canManage, NewsConvertEventDTO input);

        /// <summary>
        /// Sends the category alert of a news item (Parish.usp_NewsCategoryAlert_Send): adds the in-app notifications and returns the users to mail.
        /// </summary>
        /// <param name="newsId">The news item.</param>
        /// <returns>The users whose Email switches are on; empty for a draft.</returns>
        Task<List<NewsAlertRecipientResult>> SendCategoryAlertAsync(int newsId);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an item of the caller's scope and replaces its parishes, roles and tags.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the News feature.</param>
        /// <param name="input">The form with the identifier (the description already sanitized).</param>
        /// <returns>The outcome: a NewsSaveStatus.</returns>
        Task<NewsSaveResult> UpdateAsync(bool canManage, NewsUpdateDTO input);

        /// <summary>
        /// Sets or removes the banner of an editable item.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the News feature.</param>
        /// <param name="input">The item and the stored banner; null names remove it (only NewsId, OriginalName and StoredName are read).</param>
        /// <returns>The outcome with the replaced or removed banner the service deletes.</returns>
        Task<NewsBannerChangeResult> SetBannerAsync(bool canManage, NewsFileStoreDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) an item of the caller's scope; its files stay.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the News feature.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome: a NewsSaveStatus.</returns>
        Task<NewsSaveResult> DeleteAsync(bool canManage, int id);

        /// <summary>
        /// Removes a gallery image or attachment of an editable item.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the News feature.</param>
        /// <param name="newsId">The item.</param>
        /// <param name="fileId">The file.</param>
        /// <returns>The outcome with the stored file the service deletes.</returns>
        Task<NewsFileRemoveResult> RemoveFileAsync(bool canManage, int newsId, int fileId);

        #endregion DELETE Methods
    }
}
