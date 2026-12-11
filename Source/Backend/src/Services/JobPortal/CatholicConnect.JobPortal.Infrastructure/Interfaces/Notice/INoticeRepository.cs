namespace CatholicConnect.JobPortal.Infrastructure.Interfaces.Notice
{
    /// <summary>
    /// Data access of the in-app notices of the signed-in account (JobPortal.usp_Notice_Manage, script 722), phase JP5.
    /// </summary>
    public interface INoticeRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the notices, newest first (usp_Notice_Manage ActionId 4).
        /// </summary>
        /// <param name="query">The unread filter and the paging.</param>
        /// <returns>The Result (1 or -2) and the page.</returns>
        Task<HiringPageResult<NoticeResult>> GetNoticesAsync(NoticeQueryDTO query);

        /// <summary>
        /// Reads the unread count (usp_Notice_Manage ActionId 3).
        /// </summary>
        /// <returns>The Result and the count.</returns>
        Task<NoticeCountResult> GetUnreadNoticeCountAsync();

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Marks one notice of the account read (usp_Notice_Manage ActionId 1).
        /// </summary>
        /// <param name="id">The notice id.</param>
        /// <returns>1, or a HiringStatus code.</returns>
        Task<HiringResult> MarkNoticeReadAsync(long id);

        /// <summary>
        /// Marks every unread notice of the account read (usp_Notice_Manage ActionId 2).
        /// </summary>
        /// <returns>1, or a HiringStatus code.</returns>
        Task<HiringResult> MarkAllNoticesReadAsync();

        #endregion PUT Methods
    }
}
