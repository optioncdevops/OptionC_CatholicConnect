namespace CatholicConnect.Parish.Infrastructure.Models.Input.CommunicationCenter
{
    /// <summary>
    /// Input DTO naming one row of the Communication Center (a prayer request or a conversation). Bound from the JSON body of the mark actions.
    /// </summary>
    public class CommunicationIdDTO
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The switches of one news category of the signed-in user: which channels bring a new news item of the category.
    /// </summary>
    public class NewsCategorySubscriptionDTO
    {
        /// <summary>Gets or sets the news category (dbo.NewsCategory).</summary>
        public int CategoryId { get; set; }

        /// <summary>Gets or sets a value indicating whether a text message is sent.</summary>
        public bool Sms { get; set; }

        /// <summary>Gets or sets a value indicating whether an email is sent.</summary>
        public bool Email { get; set; }

        /// <summary>Gets or sets a value indicating whether an in-app notification is written.</summary>
        public bool Notification { get; set; }
    }

    /// <summary>
    /// Input DTO of the alert preferences of the signed-in user: the master switch of each channel, the quiet hours and the switches per news category. Bound
    /// from the JSON body of CommunicationCenterController.SaveCommunicationPreferences.
    /// </summary>
    public class CommunicationPreferenceDTO
    {
        /// <summary>Gets or sets a value indicating whether text messages are sent at all.</summary>
        public bool SmsOn { get; set; }

        /// <summary>Gets or sets a value indicating whether emails are sent at all.</summary>
        public bool EmailOn { get; set; }

        /// <summary>Gets or sets a value indicating whether in-app notifications are written at all.</summary>
        public bool NotificationOn { get; set; }

        /// <summary>Gets or sets the start of the quiet hours (HH:mm, local time), or null for none.</summary>
        public string? QuietFrom { get; set; }

        /// <summary>Gets or sets the end of the quiet hours (HH:mm, local time), or null for none.</summary>
        public string? QuietUntil { get; set; }

        /// <summary>Gets or sets the switches per news category.</summary>
        public List<NewsCategorySubscriptionDTO> Categories { get; set; } = [];
    }

    /// <summary>
    /// Input DTO of a new prayer request of the signed-in user. Bound from the JSON body of CommunicationCenterController.SavePrayerRequest.
    /// </summary>
    public class PrayerRequestDTO
    {
        /// <summary>Gets or sets whom the request is for, or null.</summary>
        public string? PrayFor { get; set; }

        /// <summary>Gets or sets the category (Healing, Family ...).</summary>
        public string Category { get; set; } = string.Empty;

        /// <summary>Gets or sets the intention.</summary>
        public string Intention { get; set; } = string.Empty;

        /// <summary>Gets or sets who may see it: 1 all, 2 parish prayer wall, 3 prayer chain only, 4 clergy only.</summary>
        public byte Visibility { get; set; }

        /// <summary>Gets or sets the last day the request is shown.</summary>
        public DateTime ValidUntil { get; set; }

        /// <summary>Gets or sets a value indicating whether the request is also read in the Prayers of the Faithful.</summary>
        public bool IncludeAtMass { get; set; }

        /// <summary>Gets or sets a value indicating whether a priest is asked to contact the user.</summary>
        public bool PriestContact { get; set; }
    }

    /// <summary>
    /// The text of a message of a conversation; the base of the start and reply inputs.
    /// </summary>
    public class ConversationBodyDTO
    {
        /// <summary>Gets or sets the message (plain text).</summary>
        public string Body { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of a new conversation with the parish office. Bound from the JSON body of CommunicationCenterController.StartConversation.
    /// </summary>
    public class ConversationStartDTO: ConversationBodyDTO
    {
        /// <summary>Gets or sets the subject.</summary>
        public string Subject { get; set; } = string.Empty;

        /// <summary>Gets or sets the pastor or associate pastor the message goes to, or null for the parish office.</summary>
        public int? RecipientUserId { get; set; }
    }

    /// <summary>
    /// Input DTO of a reply in a conversation. Bound from the JSON body of CommunicationCenterController.ReplyConversation.
    /// </summary>
    public class ConversationReplyDTO: ConversationBodyDTO
    {
        /// <summary>Gets or sets the conversation.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO of a file attached to the caller's own message. Bound from the multipart form of CommunicationCenterController.SaveConversationAttachment.
    /// </summary>
    public class ConversationAttachmentDTO
    {
        /// <summary>Gets or sets the message (the id ReplyConversation answered).</summary>
        public int MessageId { get; set; }

        /// <summary>Gets or sets the file (PDF, PNG, JPEG or WebP, at most 10 MB).</summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// The row written for a stored attachment: the names and type the server chose. Built by the service, never bound from a request.
    /// </summary>
    public class ConversationAttachmentRecordDTO
    {
        /// <summary>Gets or sets the message.</summary>
        public int MessageId { get; set; }

        /// <summary>Gets or sets the server-chosen file name (GUID and extension).</summary>
        public string StoredFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the client's file name without any folder.</summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the media type read from the file's first bytes.</summary>
        public string ContentType { get; set; } = string.Empty;

        /// <summary>Gets or sets the size in bytes.</summary>
        public long FileSize { get; set; }
    }

    /// <summary>
    /// Query of a Communication Center list (prayer wall, my requests, clergy requests, conversations): the shared paging only.
    /// </summary>
    public class CommunicationQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Query of the messages of one conversation: the conversation and the paging. Bound from the query string of CommunicationCenterController.GetConversationMessages.
    /// </summary>
    public class ConversationMessageQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the conversation.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the pastor letters or the parish bulletins: the kind and the paging. Bound from the query string of CommunicationCenterController.GetPastorPosts.
    /// </summary>
    public class PastorPostQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the kind: 1 letter, 2 bulletin.</summary>
        public byte PostType { get; set; }
    }

    /// <summary>
    /// Input DTO of a new pastor letter or parish bulletin. Bound from the JSON body of CommunicationCenterController.SavePastorPost.
    /// </summary>
    public class PastorPostDTO
    {
        /// <summary>Gets or sets the kind: 1 letter, 2 bulletin.</summary>
        public byte PostType { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the short summary shown in the list, or null.</summary>
        public string? Summary { get; set; }

        /// <summary>Gets or sets the text (plain text; paragraphs split by blank lines).</summary>
        public string Body { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of one newsletter subscription of the signed-in user. Bound from the JSON body of CommunicationCenterController.SaveNewsletterSubscription.
    /// </summary>
    public class NewsletterSubscriptionDTO
    {
        /// <summary>Gets or sets the publication (dbo.NewsletterPublication).</summary>
        public int PublicationId { get; set; }

        /// <summary>Gets or sets a value indicating whether the user receives it.</summary>
        public bool IsSubscribed { get; set; }
    }
}
