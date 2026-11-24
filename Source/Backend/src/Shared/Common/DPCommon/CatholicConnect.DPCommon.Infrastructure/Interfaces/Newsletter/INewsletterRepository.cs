namespace CatholicConnect.DPCommon.Infrastructure.Interfaces.Newsletter
{
    /// <summary>
    /// Data access of the Newsletter feature shared by the Diocese and Parish portals (dbo.usp_Newsletter_Manage, script 163). The diocese, the parish (none for a Diocese portal
    /// user) and the caller come from UserContextData; canManage is the caller's Read/Write right on the Newsletter feature, read by the service through GetAccessRightAsync.
    /// </summary>
    public interface INewsletterRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the right of the signed-in user to the Newsletter feature of the calling portal (Diocese.usp_ModuleRight_GetAccess and feature 61 for the Diocese portal,
        /// Parish.usp_ModuleRight_GetAccess and feature 20 for the Parish portal), chosen by the portal and never by the token.
        /// </summary>
        /// <param name="portal">The calling portal.</param>
        /// <returns>1 Read/Write, 2 Read Only, 0 Deny.</returns>
        Task<int> GetAccessRightAsync(NewsletterPortal portal);

        /// <summary>
        /// Reads one page of the newsletters the caller may see, and the total count.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Newsletter feature.</param>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<NewsletterListResult>> GetListAsync(bool canManage, NewsletterQueryDTO query);

        /// <summary>
        /// Reads one newsletter the caller may see with its parishes, roles and issue file.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Newsletter feature.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The newsletter, or null when it is not visible.</returns>
        Task<NewsletterDetailResult?> GetByIdAsync(bool canManage, int id);

        /// <summary>
        /// Reads the publications, the roles and (Diocese portal) the parishes the form offers.
        /// </summary>
        /// <returns>The options.</returns>
        Task<NewsletterOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Reads the stored cover (no kind) or issue file (kind 2) of a newsletter the caller may see.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Newsletter feature.</param>
        /// <param name="newsletterId">The newsletter.</param>
        /// <param name="kind">NewsletterFileKind.IssueFile for the issue file, or null for the cover.</param>
        /// <returns>The stored file, or null.</returns>
        Task<NewsletterStoredFileResult?> GetStoredFileAsync(bool canManage, int newsletterId, NewsletterFileKind? kind);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a newsletter in the caller's scope with its parishes and roles.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Newsletter feature.</param>
        /// <param name="input">The form.</param>
        /// <returns>The outcome: the new identifier, or a NewsletterSaveStatus.</returns>
        Task<NewsletterSaveResult> AddAsync(bool canManage, NewsletterDTO input);

        /// <summary>
        /// Records the stored issue file of an editable newsletter; it replaces the previous one.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Newsletter feature.</param>
        /// <param name="input">The stored file.</param>
        /// <returns>The outcome: the new file identifier or a NewsletterSaveStatus, and the replaced file the service deletes.</returns>
        Task<NewsletterFileReplaceResult> AddFileAsync(bool canManage, NewsletterFileStoreDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a newsletter of the caller's scope and replaces its parishes and roles.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Newsletter feature.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome: a NewsletterSaveStatus.</returns>
        Task<NewsletterSaveResult> UpdateAsync(bool canManage, NewsletterUpdateDTO input);

        /// <summary>
        /// Sets or removes the cover of an editable newsletter.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Newsletter feature.</param>
        /// <param name="input">The newsletter and the stored cover; null names remove it (only NewsletterId, OriginalName and StoredName are read).</param>
        /// <returns>The outcome with the replaced or removed cover the service deletes.</returns>
        Task<NewsletterFileReplaceResult> SetCoverAsync(bool canManage, NewsletterFileStoreDTO input);

        /// <summary>
        /// Makes a newsletter of the caller's scope the current issue of its publication (clearing the other one), or not current.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Newsletter feature.</param>
        /// <param name="input">The newsletter and the flag.</param>
        /// <returns>The outcome: a NewsletterSaveStatus.</returns>
        Task<NewsletterSaveResult> SetCurrentAsync(bool canManage, NewsletterCurrentDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a newsletter of the caller's scope; its files stay.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Newsletter feature.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome: a NewsletterSaveStatus.</returns>
        Task<NewsletterSaveResult> DeleteAsync(bool canManage, int id);

        /// <summary>
        /// Removes the issue file of an editable newsletter that is not a Published File newsletter.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Newsletter feature.</param>
        /// <param name="newsletterId">The newsletter.</param>
        /// <returns>The outcome with the stored file the service deletes.</returns>
        Task<NewsletterFileRemoveResult> RemoveFileAsync(bool canManage, int newsletterId);

        #endregion DELETE Methods
    }
}
