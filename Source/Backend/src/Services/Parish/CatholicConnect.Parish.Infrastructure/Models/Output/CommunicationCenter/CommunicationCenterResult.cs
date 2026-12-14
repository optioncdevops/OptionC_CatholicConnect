namespace CatholicConnect.Parish.Infrastructure.Models.Output.CommunicationCenter
{
    /// <summary>
    /// The switches of one news category of the signed-in user (Parish.usp_CommunicationPreference_Manage ActionId 1).
    /// </summary>
    public class NewsCategorySubscriptionResult
    {
        /// <summary>Gets or sets the news category.</summary>
        public int CategoryId { get; set; }

        /// <summary>Gets or sets the name of the category.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether a text message is sent.</summary>
        public bool Sms { get; set; }

        /// <summary>Gets or sets a value indicating whether an email is sent.</summary>
        public bool Email { get; set; }

        /// <summary>Gets or sets a value indicating whether an in-app notification is written.</summary>
        public bool Notification { get; set; }
    }

    /// <summary>
    /// The alert preferences of the signed-in user (ActionId 1): the channels, the quiet hours and the news categories.
    /// </summary>
    public class CommunicationPreferenceResult
    {
        /// <summary>Gets or sets a value indicating whether text messages are sent at all.</summary>
        public bool SmsOn { get; set; }

        /// <summary>Gets or sets a value indicating whether emails are sent at all.</summary>
        public bool EmailOn { get; set; }

        /// <summary>Gets or sets a value indicating whether in-app notifications are written at all.</summary>
        public bool NotificationOn { get; set; }

        /// <summary>Gets or sets the start of the quiet hours (HH:mm), or null.</summary>
        public string? QuietFrom { get; set; }

        /// <summary>Gets or sets the end of the quiet hours (HH:mm), or null.</summary>
        public string? QuietUntil { get; set; }

        /// <summary>Gets or sets the news categories of the diocese with the user's switches.</summary>
        public IReadOnlyList<NewsCategorySubscriptionResult> Categories { get; set; } = [];

        /// <summary>
        /// Gets or sets a value indicating whether the parish holds Arc Alerts in CFR, so the SMS and Email switches are also applied to Arc Alerts. Not read from the database:
        /// set by the service from CFR (false when CFR is not configured or cannot be reached).
        /// </summary>
        public bool ArcAlertsEnabled { get; set; }
    }

    /// <summary>
    /// One prayer request (Parish.usp_PrayerRequest_Manage ActionIds 3 to 5).
    /// </summary>
    public class PrayerRequestResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets whom the request is for, or null.</summary>
        public string? PrayFor { get; set; }

        /// <summary>Gets or sets the category.</summary>
        public string Category { get; set; } = string.Empty;

        /// <summary>Gets or sets the intention.</summary>
        public string Intention { get; set; } = string.Empty;

        /// <summary>Gets or sets who may see it: 1 all, 2 parish prayer wall, 3 prayer chain only, 4 clergy only.</summary>
        public byte Visibility { get; set; }

        /// <summary>Gets or sets the last day the request is shown.</summary>
        public DateTime ValidUntil { get; set; }

        /// <summary>Gets or sets a value indicating whether the request is also read at Sunday Mass.</summary>
        public bool IncludeAtMass { get; set; }

        /// <summary>Gets or sets a value indicating whether a priest is asked to contact the requester.</summary>
        public bool PriestContact { get; set; }

        /// <summary>Gets or sets when the request was made (UTC).</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Gets or sets the first name and the initial of the last name of the requester.</summary>
        public string RequestedBy { get; set; } = string.Empty;

        /// <summary>Gets or sets how many people prayed.</summary>
        public int PrayedCount { get; set; }

        /// <summary>Gets or sets a value indicating whether the signed-in user prayed.</summary>
        public bool PrayedByMe { get; set; }
    }

    /// <summary>
    /// One conversation of the inbox (Parish.usp_Conversation_Manage ActionId 4).
    /// </summary>
    public class ConversationResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the subject.</summary>
        public string Subject { get; set; } = string.Empty;

        /// <summary>Gets or sets when the last message was sent (UTC).</summary>
        public DateTime LastMessageAt { get; set; }

        /// <summary>Gets or sets the name of the member who started it.</summary>
        public string MemberName { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the priest it was sent to, or null when it went to the parish office.</summary>
        public string? RecipientName { get; set; }

        /// <summary>Gets or sets a value indicating whether the signed-in user started it.</summary>
        public bool IsMine { get; set; }

        /// <summary>Gets or sets the start of the last message, or null.</summary>
        public string? LastMessage { get; set; }

        /// <summary>Gets or sets the number of messages of the other side the user has not read.</summary>
        public int UnreadCount { get; set; }
    }

    /// <summary>
    /// One priest of the parish a member may write to (Parish.usp_Conversation_Manage ActionId 6).
    /// </summary>
    public class MessageRecipientResult
    {
        /// <summary>Gets or sets the user of the priest.</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the role (Pastor or Associate Pastor).</summary>
        public string RoleName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One message of a conversation (ActionId 5).
    /// </summary>
    public class ConversationMessageResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the message.</summary>
        public string Body { get; set; } = string.Empty;

        /// <summary>Gets or sets when it was sent (UTC).</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Gets or sets when the other side read it (UTC), or null.</summary>
        public DateTime? ReadAt { get; set; }

        /// <summary>Gets or sets the name of the sender.</summary>
        public string FromName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the signed-in user sent it.</summary>
        public bool IsMine { get; set; }

        /// <summary>Gets or sets the files attached to the message (ActionId 5, result set 3).</summary>
        public List<ConversationAttachmentResult> Attachments { get; set; } = [];
    }

    /// <summary>
    /// One file attached to a message (Parish.usp_Conversation_Manage ActionId 5, result set 3). The stored name never leaves the server.
    /// </summary>
    public class ConversationAttachmentResult
    {
        /// <summary>Gets or sets the identifier (used to download it).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the message.</summary>
        public int MessageId { get; set; }

        /// <summary>Gets or sets the client's file name.</summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the media type.</summary>
        public string ContentType { get; set; } = string.Empty;

        /// <summary>Gets or sets the size in bytes.</summary>
        public long FileSize { get; set; }
    }

    /// <summary>
    /// Where one attachment is stored (Parish.usp_ConversationAttachment_Manage ActionId 2); read by the service only, never sent to the browser.
    /// </summary>
    public class ConversationAttachmentFileResult
    {
        /// <summary>Gets or sets the server-chosen file name.</summary>
        public string StoredFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the client's file name.</summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the media type.</summary>
        public string ContentType { get; set; } = string.Empty;
    }

    /// <summary>
    /// One newsletter publication with the subscription of the signed-in user (Parish.usp_NewsletterSubscription_Manage ActionId 1).
    /// </summary>
    public class NewsletterSubscriptionResult
    {
        /// <summary>Gets or sets the publication.</summary>
        public int PublicationId { get; set; }

        /// <summary>Gets or sets the name of the publication.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the user receives it.</summary>
        public bool IsSubscribed { get; set; }
    }

    /// <summary>
    /// The outcome row of a save or mark action: a new identifier, a status or the number of rows changed.
    /// </summary>
    public class CommunicationSaveResult
    {
        /// <summary>Gets or sets the outcome.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// One pastor letter or parish bulletin (Parish.usp_PastorPost_Manage ActionId 1).
    /// </summary>
    public class PastorPostResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the kind: 1 letter, 2 bulletin.</summary>
        public byte PostType { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the short summary, or null.</summary>
        public string? Summary { get; set; }

        /// <summary>Gets or sets the text.</summary>
        public string Body { get; set; } = string.Empty;

        /// <summary>Gets or sets when it was published (UTC).</summary>
        public DateTime PublishedAt { get; set; }

        /// <summary>Gets or sets the name of the person who published it.</summary>
        public string AuthorName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The tile of the Pastor And Bulletin tab (ActionId 4): posts of the last 7 days and whether the caller may publish.
    /// </summary>
    public class PastorPostSummaryResult
    {
        /// <summary>Gets or sets the number of letters and bulletins published in the last 7 days.</summary>
        public int NewCount { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller is parish office staff and may publish.</summary>
        public bool CanPublish { get; set; }
    }
}
