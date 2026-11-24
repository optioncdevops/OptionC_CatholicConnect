namespace CatholicConnect.DPCommon.Application.Contracts.Circular
{
    /// <summary>
    /// Business logic of the Circulars feature shared by the Diocese and Parish portals: the circulars of the caller's scope and, read only in the Parish portal, the diocese
    /// circulars targeted to the parish and the caller's roles; the circular file and the attachments; withdraw and republish; the acknowledgment per parish (Parish portal) and
    /// its report (Diocese portal). Every method takes the calling portal, fixed by its controller; a token of the other portal is refused with Forbidden.
    /// </summary>
    public interface ICircularService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the circulars the caller may see.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing a PagedResult of CircularListResult.</returns>
        Task<ResultArgs> GetListAsync(CircularPortal portal, CircularQueryDTO query);

        /// <summary>
        /// Returns one circular the caller may see with its parishes, roles, files and the acknowledgment.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing a CircularDetailResult.</returns>
        Task<ResultArgs> GetByIdAsync(CircularPortal portal, int id);

        /// <summary>
        /// Returns the categories, the issuers, the languages, the roles and (Diocese portal) the parishes the form offers.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <returns>ResultArgs containing a CircularOptionsResult.</returns>
        Task<ResultArgs> GetOptionsAsync(CircularPortal portal);

        /// <summary>
        /// Returns at most 20 circulars of the caller's owner that the edited (or a new) circular can supersede.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="query">The search and the circular being edited.</param>
        /// <returns>ResultArgs containing a list of CircularSupersedeOptionResult.</returns>
        Task<ResultArgs> GetSupersedeOptionsAsync(CircularPortal portal, CircularSupersedeQueryDTO query);

        /// <summary>
        /// Returns the circular file (a PDF with its file name) of a circular the caller may see.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="circularId">The circular.</param>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        Task<ResultArgs> GetCircularFileAsync(CircularPortal portal, int circularId);

        /// <summary>
        /// Returns an attachment (a PDF with its file name, an image inline) of a circular the caller may see.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="circularId">The circular.</param>
        /// <param name="fileId">The attachment.</param>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        Task<ResultArgs> GetAttachmentAsync(CircularPortal portal, int circularId, int fileId);

        /// <summary>
        /// Returns the acknowledgment report of a diocese circular (Diocese portal manager): the summary and one page of the target parishes.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="query">The circular, the paging, search, sort and status filter.</param>
        /// <returns>ResultArgs containing a CircularAcknowledgmentReportResult.</returns>
        Task<ResultArgs> GetAcknowledgmentReportAsync(CircularPortal portal, CircularAcknowledgmentQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a circular in the caller's scope; an empty number is assigned.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddAsync(CircularPortal portal, CircularDTO input);

        /// <summary>
        /// Stores the circular file (a PDF) of an editable circular, replacing the previous one.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The circular and the file.</param>
        /// <returns>ResultArgs with the outcome and the new file identifier.</returns>
        Task<ResultArgs> UploadCircularFileAsync(CircularPortal portal, CircularFileUploadDTO input);

        /// <summary>
        /// Stores an attachment (a PDF, PNG or JPEG) of an editable circular.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The circular and the file.</param>
        /// <returns>ResultArgs with the outcome and the new file identifier.</returns>
        Task<ResultArgs> UploadAttachmentAsync(CircularPortal portal, CircularAttachmentUploadDTO input);

        /// <summary>
        /// Records the acknowledgment of a diocese circular by the caller's parish (Parish portal, Read/Write).
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The circular.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AcknowledgeAsync(CircularPortal portal, CircularIdDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a circular of the caller's scope; an empty number keeps the number.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(CircularPortal portal, CircularUpdateDTO input);

        /// <summary>
        /// Withdraws a Published circular or republishes a Withdrawn one of the caller's scope.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The circular and the new status.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SetStatusAsync(CircularPortal portal, CircularStatusDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a circular of the caller's scope.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(CircularPortal portal, int id);

        /// <summary>
        /// Removes the circular file of an editable Draft circular.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="circularId">The circular.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteCircularFileAsync(CircularPortal portal, int circularId);

        /// <summary>
        /// Removes an attachment of an editable circular.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="circularId">The circular.</param>
        /// <param name="fileId">The attachment.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAttachmentAsync(CircularPortal portal, int circularId, int fileId);

        #endregion DELETE Methods
    }
}
