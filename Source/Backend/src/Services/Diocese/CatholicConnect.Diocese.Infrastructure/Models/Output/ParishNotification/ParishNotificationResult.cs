namespace CatholicConnect.Diocese.Infrastructure.Models.Output.ParishNotification
{
    /// <summary>
    /// A parish notification as the list shows it (Diocese.usp_ParishNotification_Manage ActionId 3): no text.
    /// </summary>
    public class ParishNotificationSummaryResult
    {
        /// <summary>
        /// Gets or sets the notification identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the title.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets which parishes it was sent to: every parish, one vicariate or chosen parishes.
        /// </summary>
        public ParishNotificationScope Scope { get; set; }

        /// <summary>
        /// Gets or sets the name of the vicariate (scope 2), or null.
        /// </summary>
        public string? VicariateName { get; set; }

        /// <summary>
        /// Gets or sets the number of parishes it was sent to.
        /// </summary>
        public int ParishCount { get; set; }

        /// <summary>
        /// Gets or sets the number of parish users who received it.
        /// </summary>
        public int RecipientCount { get; set; }

        /// <summary>
        /// Gets or sets whether the parish administrators (Admin, Pastor) received it.
        /// </summary>
        public bool ToAdministrators { get; set; }

        /// <summary>
        /// Gets or sets whether the parish staff received it.
        /// </summary>
        public bool ToStaff { get; set; }

        /// <summary>
        /// Gets or sets when it was sent (UTC).
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Gets or sets the name of the user who sent it, or null.
        /// </summary>
        public string? CreatedByName { get; set; }

        /// <summary>
        /// Gets or sets when it was cancelled (UTC), or null while it is live.
        /// </summary>
        public DateTime? CancelledAt { get; set; }

        /// <summary>
        /// Gets or sets the first day the notification is meant for (date only), or null for a notification sent before the dates were asked (script 487).
        /// </summary>
        public DateTime? StartDate { get; set; }

        /// <summary>
        /// Gets or sets the last day the notification is meant for (date only), or null for a notification sent before the dates were asked (script 487).
        /// </summary>
        public DateTime? EndDate { get; set; }
    }

    /// <summary>
    /// A parish notification with its text and its target parishes (Diocese.usp_ParishNotification_Manage ActionId 4). It is a type of its own because Dapper caches the reader of a
    /// procedure per result type, and the list and the single-row read of one procedure must not share a type.
    /// </summary>
    public class ParishNotificationResult: ParishNotificationSummaryResult
    {
        /// <summary>
        /// Gets or sets the notification text (plain text).
        /// </summary>
        public string Content { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the parishes it was sent to, by name.
        /// </summary>
        public List<ParishNotificationParishResult> Parishes { get; set; } = [];
    }

    /// <summary>
    /// An identifier and a name: the shared columns of the target parishes and of the options of the form.
    /// </summary>
    public class ParishNotificationOptionResult
    {
        /// <summary>
        /// Gets or sets the identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// One target parish of a notification (Diocese.usp_ParishNotification_Manage ActionId 4, second result set).
    /// </summary>
    public class ParishNotificationParishResult: ParishNotificationOptionResult
    {
    }

    /// <summary>
    /// One live vicariate of the diocese (Diocese.usp_ParishNotification_Manage ActionId 5, first result set).
    /// </summary>
    public class ParishNotificationVicariateOptionResult: ParishNotificationOptionResult
    {
    }

    /// <summary>
    /// One live parish of the diocese with its vicariate (Diocese.usp_ParishNotification_Manage ActionId 5, second result set).
    /// </summary>
    public class ParishNotificationParishOptionResult: ParishNotificationOptionResult
    {
        /// <summary>
        /// Gets or sets the vicariate of the parish, or null.
        /// </summary>
        public int? VicariateId { get; set; }
    }

    /// <summary>
    /// The lists of the notification form: the vicariates and the parishes of the diocese, by name.
    /// </summary>
    public class ParishNotificationOptionsResult
    {
        /// <summary>
        /// Gets or sets the live vicariates of the diocese.
        /// </summary>
        public List<ParishNotificationVicariateOptionResult> Vicariates { get; set; } = [];

        /// <summary>
        /// Gets or sets the live parishes of the diocese.
        /// </summary>
        public List<ParishNotificationParishOptionResult> Parishes { get; set; } = [];
    }

    /// <summary>
    /// The result codes of the insert and cancel actions of Diocese.usp_ParishNotification_Manage (an insert returns the new id when positive).
    /// </summary>
    public enum ParishNotificationSaveStatus
    {
        /// <summary>The notification is already cancelled.</summary>
        AlreadyCancelled = -5,

        /// <summary>No parish user matches the chosen recipients; nothing was sent.</summary>
        NoRecipient = -4,

        /// <summary>A chosen parish is not a live parish of the diocese.</summary>
        ParishInvalid = -3,

        /// <summary>The vicariate is not a live vicariate of the diocese.</summary>
        VicariateInvalid = -2,

        /// <summary>The notification is not a live notification of the diocese.</summary>
        NotFound = 0,

        /// <summary>The notification was cancelled.</summary>
        Done = 1
    }
}
