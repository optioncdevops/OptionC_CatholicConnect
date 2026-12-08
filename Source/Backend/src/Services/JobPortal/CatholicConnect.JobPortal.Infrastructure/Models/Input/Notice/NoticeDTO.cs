namespace CatholicConnect.JobPortal.Infrastructure.Models.Input.Notice
{
    /// <summary>
    /// Query of NoticeController.GetNotices (PHASE.md D5-11): the paging (page size at most HiringLimits.PageSizeMax) and whether only the unread notices are
    /// listed; always newest first.
    /// </summary>
    public class NoticeQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets a value indicating whether only the unread notices are listed.
        /// </summary>
        public bool? UnreadOnly { get; set; }
    }
}
