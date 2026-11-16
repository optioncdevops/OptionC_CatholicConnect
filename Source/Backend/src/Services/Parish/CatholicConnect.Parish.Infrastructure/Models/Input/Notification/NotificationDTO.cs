namespace CatholicConnect.Parish.Infrastructure.Models.Input.Notification
{
    /// <summary>
    /// Query of the signed-in user's notifications: the paging and whether only the unread ones are listed. Bound from the query string of
    /// NotificationController.GetNotifications.
    /// </summary>
    public class NotificationQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets a value indicating whether only the unread notifications are listed.</summary>
        public bool UnreadOnly { get; set; }
    }

    /// <summary>
    /// Input DTO naming one notification of the signed-in user. Bound from the JSON body of NotificationController.MarkNotificationRead.
    /// </summary>
    public class NotificationIdDTO
    {
        /// <summary>Gets or sets the identifier of the notification.</summary>
        public int Id { get; set; }
    }
}
