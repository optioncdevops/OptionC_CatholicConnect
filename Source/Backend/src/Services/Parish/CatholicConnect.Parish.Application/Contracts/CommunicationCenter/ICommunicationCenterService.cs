namespace CatholicConnect.Parish.Application.Contracts.CommunicationCenter
{
    /// <summary>
    /// Business logic of the Communication Center of the Parish microservice (the page opened by the bell): the alert preferences with the news category
    /// switches, the prayer requests, the conversations with the parish office and the newsletter subscriptions of the signed-in user. Every method answers a
    /// ResultArgs with an explicit status code and message.
    /// </summary>
    public interface ICommunicationCenterService
    {
        #region GET Methods

        /// <summary>
        /// Returns the alert preferences of the user and the news categories of the diocese with the user's switches.
        /// </summary>
        /// <returns>ResultArgs containing a CommunicationPreferenceResult.</returns>
        Task<ResultArgs> GetPreferencesAsync();

        /// <summary>
        /// Returns one page of prayer requests: the live wall, the user's own, or (for a role other than member) those the clergy see.
        /// </summary>
        /// <param name="action">DefaultNumber.Three for the wall, Four for the user's own, Five for the clergy list.</param>
        /// <param name="query">The paging.</param>
        /// <returns>ResultArgs containing a PagedResult of PrayerRequestResult.</returns>
        Task<ResultArgs> GetPrayerRequestsAsync(DefaultNumber action, PagedQueryDTO query);

        /// <summary>
        /// Returns one page of the conversations the user may see.
        /// </summary>
        /// <param name="query">The paging and the subject search.</param>
        /// <returns>ResultArgs containing a PagedResult of ConversationResult.</returns>
        Task<ResultArgs> GetConversationsAsync(PagedQueryDTO query);

        /// <summary>
        /// Returns one page of the messages of a conversation the user may see.
        /// </summary>
        /// <param name="query">The conversation and the paging.</param>
        /// <returns>ResultArgs containing a PagedResult of ConversationMessageResult.</returns>
        Task<ResultArgs> GetConversationMessagesAsync(ConversationMessageQueryDTO query);

        /// <summary>
        /// Returns the newsletter publications of the diocese with the user's subscriptions.
        /// </summary>
        /// <returns>ResultArgs containing the publications.</returns>
        Task<ResultArgs> GetNewsletterSubscriptionsAsync();

        /// <summary>
        /// Returns the pastor and the associate pastors of the parish a new message can go to (besides the parish office).
        /// </summary>
        /// <returns>ResultArgs containing the list of MessageRecipientResult.</returns>
        Task<ResultArgs> GetMessageRecipientsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores a new prayer request of the user.
        /// </summary>
        /// <param name="input">The request.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddPrayerRequestAsync(PrayerRequestDTO input);

        /// <summary>
        /// Starts a conversation of the user with the parish office.
        /// </summary>
        /// <param name="input">The subject and the first message.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> StartConversationAsync(ConversationStartDTO input);

        /// <summary>
        /// Adds a message to a conversation the user may see.
        /// </summary>
        /// <param name="input">The conversation and the message.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ReplyConversationAsync(ConversationReplyDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Stores the alert preferences and the news category switches of the user.
        /// </summary>
        /// <param name="input">The preferences.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SavePreferencesAsync(CommunicationPreferenceDTO input);

        /// <summary>
        /// Turns "I prayed" on or off for a live wall request.
        /// </summary>
        /// <param name="input">The request.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> TogglePrayedAsync(CommunicationIdDTO input);

        /// <summary>
        /// Marks the unread messages of the other side of a conversation read.
        /// </summary>
        /// <param name="input">The conversation.</param>
        /// <returns>ResultArgs with the outcome and the number of messages marked.</returns>
        Task<ResultArgs> MarkConversationReadAsync(CommunicationIdDTO input);

        /// <summary>
        /// Stores one newsletter subscription of the user.
        /// </summary>
        /// <param name="input">The publication and the switch.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveNewsletterSubscriptionAsync(NewsletterSubscriptionDTO input);

        /// <summary>
        /// Turns every newsletter subscription of the user off.
        /// </summary>
        /// <returns>ResultArgs with the outcome and the number of subscriptions changed.</returns>
        Task<ResultArgs> UnsubscribeAllNewslettersAsync();

        #endregion PUT Methods
    }
}
