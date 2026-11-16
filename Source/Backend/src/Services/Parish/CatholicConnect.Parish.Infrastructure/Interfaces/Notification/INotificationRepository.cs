namespace CatholicConnect.Parish.Infrastructure.Interfaces.Notification
{
    /// <summary>
    /// Data access of the signed-in user's notifications (Parish.usp_Notification_Manage); the user and the parish come from UserContextData.
    /// </summary>
    public interface INotificationRepository
    {
        /// <summary>
        /// Reads one page of the user's notifications.
        /// </summary>
        /// <param name="query">The paging and the unread filter.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<NotificationResult>> GetListAsync(NotificationQueryDTO query);

        /// <summary>
        /// Reads the unread count and the five newest unread notifications of the user.
        /// </summary>
        /// <returns>The summary.</returns>
        Task<NotificationSummaryResult> GetSummaryAsync();

        /// <summary>
        /// Marks one notification of the user read, or every unread one when no identifier is given.
        /// </summary>
        /// <param name="id">The notification, or null for every unread one.</param>
        /// <returns>The number of rows marked.</returns>
        Task<NotificationSaveResult> MarkReadAsync(int? id);

        /// <summary>
        /// Deletes (soft delete) one notification of the user.
        /// </summary>
        /// <param name="id">The notification.</param>
        /// <returns>1 when deleted, else 0.</returns>
        Task<NotificationSaveResult> DeleteAsync(int id);
    }
}
