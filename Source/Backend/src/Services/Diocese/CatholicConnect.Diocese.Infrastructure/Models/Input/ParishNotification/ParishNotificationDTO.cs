namespace CatholicConnect.Diocese.Infrastructure.Models.Input.ParishNotification
{
    /// <summary>
    /// The identifier of a parish notification of the diocese. Bound from the request body of ParishNotificationController.CancelParishNotification.
    /// </summary>
    public class ParishNotificationCancelDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the notification to cancel.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO to send a notification to parishes. Bound from the request body of ParishNotificationController.SaveParishNotification. The diocese, the sender and the audit columns
    /// are never part of the body: they come from the token.
    /// </summary>
    public class ParishNotificationDTO
    {
        /// <summary>
        /// Gets or sets the notification title, shown in the Parish portal's header bell.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the notification text (plain text, shown as text, never as HTML).
        /// </summary>
        public string Content { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first day the notification is meant for (date only; required).
        /// </summary>
        public DateTime? StartDate { get; set; }

        /// <summary>
        /// Gets or sets the last day the notification is meant for (date only; required, never before the start date).
        /// </summary>
        public DateTime? EndDate { get; set; }

        /// <summary>
        /// Gets or sets whether the parish administrators (the Admin and Pastor roles) receive it.
        /// </summary>
        public bool ToAdministrators { get; set; }

        /// <summary>
        /// Gets or sets whether the parish staff (the Staff role) receive it.
        /// </summary>
        public bool ToStaff { get; set; }

        /// <summary>
        /// Gets or sets which parishes receive it: every parish, the parishes of one vicariate, or chosen parishes.
        /// </summary>
        public ParishNotificationScope Scope { get; set; }

        /// <summary>
        /// Gets or sets the vicariate whose parishes receive it (scope 2), or null.
        /// </summary>
        public int? VicariateId { get; set; }

        /// <summary>
        /// Gets or sets the parishes that receive it (scope 3).
        /// </summary>
        public List<int> ParishIds { get; set; } = [];
    }

    /// <summary>
    /// Query of the parish notification list: paging, search (prefix of the title) and sort (createdAt, the default, newest first; title). Bound from the query string of
    /// ParishNotificationController.GetParishNotifications.
    /// </summary>
    public class ParishNotificationQueryDTO: PagedQueryDTO
    {
    }
}
