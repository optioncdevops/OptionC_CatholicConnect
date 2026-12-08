namespace CatholicConnect.JobPortal.Application.Contracts.Notice
{
    /// <summary>
    /// The in-app notices of the signed-in account, for both roles (phase JP5, PHASE.md F6, D5-11).
    /// </summary>
    public interface INoticeService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the notices, newest first, each with its sentence built from the catalog.
        /// </summary>
        /// <param name="query">The unread filter and the paging.</param>
        /// <returns>ResultArgs with a PagedResult of NoticeResult, or the refusal.</returns>
        Task<ResultArgs> GetNoticesAsync(NoticeQueryDTO query);

        /// <summary>
        /// Returns the number of unread notices (the badge).
        /// </summary>
        /// <returns>ResultArgs with a NoticeCountResult, or the refusal.</returns>
        Task<ResultArgs> GetUnreadNoticeCountAsync();

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Marks one notice of the account read.
        /// </summary>
        /// <param name="id">The notice id.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> MarkNoticeReadAsync(long id);

        /// <summary>
        /// Marks every unread notice of the account read.
        /// </summary>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> MarkAllNoticesReadAsync();

        #endregion PUT Methods
    }
}
