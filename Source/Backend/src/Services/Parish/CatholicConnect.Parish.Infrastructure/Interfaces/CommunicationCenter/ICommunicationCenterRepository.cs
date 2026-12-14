namespace CatholicConnect.Parish.Infrastructure.Interfaces.CommunicationCenter
{
    /// <summary>
    /// Data access of the Communication Center of the Parish microservice (script 698): the alert preferences, the prayer requests, the conversations with the
    /// parish office and the newsletter subscriptions of the signed-in user. Every call acts for the user and the parish of UserContextData.
    /// </summary>
    public interface ICommunicationCenterRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the alert preferences of the user and the news categories of the diocese with the user's switches.
        /// </summary>
        /// <returns>The preferences.</returns>
        Task<CommunicationPreferenceResult> GetPreferencesAsync();

        /// <summary>
        /// Reads one page of prayer requests: the live wall, the user's own, or those the clergy see.
        /// </summary>
        /// <param name="action">DefaultNumber.Three for the wall, Four for the user's own, Five for the clergy list.</param>
        /// <param name="query">The paging.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<PrayerRequestResult>> GetPrayerRequestsAsync(DefaultNumber action, PagedQueryDTO query);

        /// <summary>
        /// Reads one page of the conversations the user may see.
        /// </summary>
        /// <param name="query">The paging and the subject search.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<ConversationResult>> GetConversationsAsync(PagedQueryDTO query);

        /// <summary>
        /// Reads one page of the messages of a conversation the user may see.
        /// </summary>
        /// <param name="query">The conversation and the paging.</param>
        /// <returns>The page and the total count; empty when the conversation is not the user's.</returns>
        Task<PagedResult<ConversationMessageResult>> GetConversationMessagesAsync(ConversationMessageQueryDTO query);

        /// <summary>
        /// Reads the newsletter publications of the diocese with the user's subscriptions.
        /// </summary>
        /// <returns>The publications.</returns>
        Task<IReadOnlyList<NewsletterSubscriptionResult>> GetNewsletterSubscriptionsAsync();

        /// <summary>
        /// Reads the pastor and the associate pastors of the parish a new message can go to.
        /// </summary>
        /// <returns>The priests (never the user).</returns>
        Task<IReadOnlyList<MessageRecipientResult>> GetMessageRecipientsAsync();

        /// <summary>
        /// Reads one page of the pastor letters or the parish bulletins of the parish.
        /// </summary>
        /// <param name="query">The kind and the paging.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<PastorPostResult>> GetPastorPostsAsync(PastorPostQueryDTO query);

        /// <summary>
        /// Reads the count of posts of the last 7 days and whether the user may publish.
        /// </summary>
        /// <returns>The summary.</returns>
        Task<PastorPostSummaryResult> GetPastorPostSummaryAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores a new prayer request of the user.
        /// </summary>
        /// <param name="input">The request.</param>
        /// <returns>The new identifier.</returns>
        Task<CommunicationSaveResult> AddPrayerRequestAsync(PrayerRequestDTO input);

        /// <summary>
        /// Starts a conversation of the user with the parish office.
        /// </summary>
        /// <param name="input">The subject and the first message.</param>
        /// <returns>The new identifier.</returns>
        Task<CommunicationSaveResult> StartConversationAsync(ConversationStartDTO input);

        /// <summary>
        /// Adds a message to a conversation the user may see.
        /// </summary>
        /// <param name="input">The conversation and the message.</param>
        /// <returns>The new message id, or 0 when the conversation is not found.</returns>
        Task<CommunicationSaveResult> ReplyConversationAsync(ConversationReplyDTO input);

        /// <summary>
        /// Writes the row of a stored attachment of the user's own message.
        /// </summary>
        /// <param name="input">The message and the stored file.</param>
        /// <returns>The new id; 0 not found; -1 the message already has 5 files.</returns>
        Task<CommunicationSaveResult> AddAttachmentAsync(ConversationAttachmentRecordDTO input);

        /// <summary>
        /// Reads where one attachment of a conversation the user may see is stored.
        /// </summary>
        /// <param name="id">The attachment.</param>
        /// <returns>The stored file, or null.</returns>
        Task<ConversationAttachmentFileResult?> GetAttachmentFileAsync(int id);

        /// <summary>
        /// Stores a new pastor letter or parish bulletin (the parish office only, checked again by the procedure).
        /// </summary>
        /// <param name="input">The post.</param>
        /// <returns>The new id, or 0 for a member.</returns>
        Task<CommunicationSaveResult> AddPastorPostAsync(PastorPostDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Stores the alert preferences and the news category switches of the user.
        /// </summary>
        /// <param name="input">The preferences.</param>
        /// <returns>1 when saved.</returns>
        Task<CommunicationSaveResult> SavePreferencesAsync(CommunicationPreferenceDTO input);

        /// <summary>
        /// Turns "I prayed" on or off for a live wall request.
        /// </summary>
        /// <param name="id">The request.</param>
        /// <returns>1 added, 2 removed, 0 not found.</returns>
        Task<CommunicationSaveResult> TogglePrayedAsync(int id);

        /// <summary>
        /// Marks the unread messages of the other side of a conversation read.
        /// </summary>
        /// <param name="id">The conversation.</param>
        /// <returns>The number of messages marked.</returns>
        Task<CommunicationSaveResult> MarkConversationReadAsync(int id);

        /// <summary>
        /// Stores one newsletter subscription of the user.
        /// </summary>
        /// <param name="input">The publication and the switch.</param>
        /// <returns>1 when saved, 0 when the publication is not found.</returns>
        Task<CommunicationSaveResult> SaveNewsletterSubscriptionAsync(NewsletterSubscriptionDTO input);

        /// <summary>
        /// Turns every newsletter subscription of the user off.
        /// </summary>
        /// <returns>The number of subscriptions changed.</returns>
        Task<CommunicationSaveResult> UnsubscribeAllNewslettersAsync();

        /// <summary>
        /// Removes a pastor letter or parish bulletin of the parish (the parish office only).
        /// </summary>
        /// <param name="id">The post.</param>
        /// <returns>1 removed; 0 not found or a member.</returns>
        Task<CommunicationSaveResult> DeletePastorPostAsync(int id);

        #endregion PUT Methods
    }
}
