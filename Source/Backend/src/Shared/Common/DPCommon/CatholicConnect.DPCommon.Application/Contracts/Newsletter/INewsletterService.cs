namespace CatholicConnect.DPCommon.Application.Contracts.Newsletter
{
    /// <summary>
    /// Business operations of the Newsletter feature shared by the Diocese and Parish portals (DPCommon). Each method takes the portal its controller is fixed to; a token of the
    /// other portal is refused (Forbidden) before any data is read. Every outcome carries an explicit status code and a catalog message.
    /// </summary>
    public interface INewsletterService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the newsletters the caller may see.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing a PagedResult of NewsletterListResult.</returns>
        Task<ResultArgs> GetListAsync(NewsletterPortal portal, NewsletterQueryDTO query);

        /// <summary>
        /// Returns one newsletter the caller may see with its parishes, roles and issue file.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing a NewsletterDetailResult.</returns>
        Task<ResultArgs> GetByIdAsync(NewsletterPortal portal, int id);

        /// <summary>
        /// Returns the publications, the roles and (Diocese portal) the parishes the form offers.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <returns>ResultArgs containing a NewsletterOptionsResult.</returns>
        Task<ResultArgs> GetOptionsAsync(NewsletterPortal portal);

        /// <summary>
        /// Returns the cover of a newsletter the caller may see as an image file.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="newsletterId">The newsletter.</param>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        Task<ResultArgs> GetCoverAsync(NewsletterPortal portal, int newsletterId);

        /// <summary>
        /// Returns the issue file of a newsletter the caller may see (a PDF with its file name, an image inline).
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="newsletterId">The newsletter.</param>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        Task<ResultArgs> GetIssueFileAsync(NewsletterPortal portal, int newsletterId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a newsletter in the caller's scope.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddAsync(NewsletterPortal portal, NewsletterDTO input);

        /// <summary>
        /// Stores the cover of an editable newsletter, replacing the previous one.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The newsletter and the image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UploadCoverAsync(NewsletterPortal portal, NewsletterCoverUploadDTO input);

        /// <summary>
        /// Stores the issue file of an editable newsletter, replacing the previous one.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The newsletter and the file.</param>
        /// <returns>ResultArgs with the outcome and the new file identifier.</returns>
        Task<ResultArgs> UploadIssueFileAsync(NewsletterPortal portal, NewsletterIssueFileUploadDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a newsletter of the caller's scope.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(NewsletterPortal portal, NewsletterUpdateDTO input);

        /// <summary>
        /// Makes a newsletter of the caller's scope the current issue of its publication, or not current.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The newsletter and the flag.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SetCurrentAsync(NewsletterPortal portal, NewsletterCurrentDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a newsletter of the caller's scope.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(NewsletterPortal portal, int id);

        /// <summary>
        /// Removes the cover of an editable newsletter.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="newsletterId">The newsletter.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RemoveCoverAsync(NewsletterPortal portal, int newsletterId);

        /// <summary>
        /// Removes the issue file of an editable newsletter that is not a Published File newsletter.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="newsletterId">The newsletter.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteIssueFileAsync(NewsletterPortal portal, int newsletterId);

        #endregion DELETE Methods
    }
}
