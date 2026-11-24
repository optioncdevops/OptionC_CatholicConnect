namespace CatholicConnect.DPCommon.Infrastructure.Interfaces.Circular
{
    /// <summary>
    /// Data access of the Circulars feature shared by the Diocese and Parish portals (dbo.usp_Circular_Manage, script 165). Every call is scoped to the diocese of the signed-in
    /// user and, for a Parish portal user, to the user's parish; the caller is the signed-in user; the right (canManage) is computed by the service from the menu right.
    /// </summary>
    public interface ICircularRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the right of the signed-in user to the Circulars feature of the calling portal: 1 Read/Write, 2 Read Only, 0 Deny.
        /// </summary>
        /// <param name="portal">The calling portal.</param>
        /// <returns>The access right value.</returns>
        Task<int> GetAccessRightAsync(CircularPortal portal);

        /// <summary>
        /// Reads one page of the circulars the caller may see, and the total count.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Circulars feature.</param>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CircularListResult>> GetListAsync(bool canManage, CircularQueryDTO query);

        /// <summary>
        /// Reads one circular the caller may see with its parishes, roles, files and the acknowledgment.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Circulars feature.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The circular, or null when it is not visible.</returns>
        Task<CircularDetailResult?> GetByIdAsync(bool canManage, int id);

        /// <summary>
        /// Reads the categories, the issuers, the languages, the roles and (Diocese portal) the parishes the form offers.
        /// </summary>
        /// <returns>The options.</returns>
        Task<CircularOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Reads at most 20 circulars of the caller's owner that can be superseded.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Circulars feature (no rows otherwise).</param>
        /// <param name="query">The search and the circular being edited.</param>
        /// <returns>The circulars.</returns>
        Task<List<CircularSupersedeOptionResult>> GetSupersedeOptionsAsync(bool canManage, CircularSupersedeQueryDTO query);

        /// <summary>
        /// Reads the stored circular file or an attachment of a circular the caller may see.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Circulars feature.</param>
        /// <param name="key">The circular, the kind and the attachment.</param>
        /// <returns>The stored file, or null.</returns>
        Task<CircularStoredFileResult?> GetStoredFileAsync(bool canManage, CircularFileKeyDTO key);

        /// <summary>
        /// Reads the acknowledgment report of a diocese circular (Diocese portal manager): the summary and one page of the target parishes.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Circulars feature.</param>
        /// <param name="query">The circular, the paging, search, sort and status filter.</param>
        /// <returns>The report, or null when the circular is not a diocese circular of the caller that requires acknowledgment.</returns>
        Task<CircularAcknowledgmentReportResult?> GetReportAsync(bool canManage, CircularAcknowledgmentQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a circular in the caller's scope with its parishes and roles; an empty number is assigned.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Circulars feature.</param>
        /// <param name="input">The form.</param>
        /// <returns>The outcome: the new identifier, or a CircularSaveStatus.</returns>
        Task<CircularSaveResult> AddAsync(bool canManage, CircularDTO input);

        /// <summary>
        /// Records a stored file of an editable circular (the circular file replaces the previous one).
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Circulars feature.</param>
        /// <param name="input">The stored file.</param>
        /// <returns>The outcome: the new file identifier or a CircularSaveStatus, and the replaced file.</returns>
        Task<CircularFileReplaceResult> AddFileAsync(bool canManage, CircularFileStoreDTO input);

        /// <summary>
        /// Records the acknowledgment of a visible diocese circular by the caller's parish (Parish portal).
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Circulars feature.</param>
        /// <param name="id">The circular.</param>
        /// <returns>The outcome: 1 or a CircularSaveStatus.</returns>
        Task<CircularSaveResult> AcknowledgeAsync(bool canManage, int id);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a circular of the caller's scope and replaces its parishes and roles; an empty number keeps the number.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Circulars feature.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome: a CircularSaveStatus.</returns>
        Task<CircularSaveResult> UpdateAsync(bool canManage, CircularUpdateDTO input);

        /// <summary>
        /// Withdraws a Published circular or republishes a Withdrawn one of the caller's scope.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Circulars feature.</param>
        /// <param name="input">The circular and the new status.</param>
        /// <returns>The outcome: a CircularSaveStatus.</returns>
        Task<CircularSaveResult> SetStatusAsync(bool canManage, CircularStatusDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a circular of the caller's scope; its files and acknowledgments stay.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Circulars feature.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome: 1 or 0.</returns>
        Task<CircularSaveResult> DeleteAsync(bool canManage, int id);

        /// <summary>
        /// Removes the circular file (not of a Published or Withdrawn circular) or an attachment of an editable circular.
        /// </summary>
        /// <param name="canManage">True when the caller holds Read/Write on the Circulars feature.</param>
        /// <param name="key">The circular, the kind and the attachment.</param>
        /// <returns>The outcome with the stored file name.</returns>
        Task<CircularFileRemoveResult> RemoveFileAsync(bool canManage, CircularFileKeyDTO key);

        #endregion DELETE Methods
    }
}
