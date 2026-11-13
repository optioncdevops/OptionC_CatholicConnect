namespace CatholicConnect.Parish.Application.Contracts.Notification
{
    /// <summary>
    /// Business logic of the signed-in user's notifications (the bell of the header and the Notifications page).
    /// </summary>
    public interface INotificationService
    {
        /// <summary>
        /// Returns one page of the user's notifications.
        /// </summary>
        /// <param name="query">The paging and the unread filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetNotificationsAsync(NotificationQueryDTO query);

        /// <summary>
        /// Returns the unread count and the five newest unread notifications.
        /// </summary>
        /// <returns>ResultArgs containing the summary.</returns>
        Task<ResultArgs> GetSummaryAsync();

        /// <summary>
        /// Marks one notification of the user read.
        /// </summary>
        /// <param name="input">The notification.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> MarkReadAsync(NotificationIdDTO input);

        /// <summary>
        /// Marks every unread notification of the user read.
        /// </summary>
        /// <returns>ResultArgs with the outcome and the number of rows marked.</returns>
        Task<ResultArgs> MarkAllReadAsync();

        /// <summary>
        /// Deletes one notification of the user.
        /// </summary>
        /// <param name="id">The notification.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(int id);
    }
}
