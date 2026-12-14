namespace CatholicConnect.Parish.API.Tests.Controllers.CommunicationCenter
{
    /// <summary>
    /// Hand-written fake of ICommunicationCenterService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeCommunicationCenterService: ICommunicationCenterService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Gets the last list action received by GetPrayerRequestsAsync.</summary>
        public DefaultNumber? LastAction { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetPreferencesAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPreferencesAsync()
        {
            return Record(nameof(GetPreferencesAsync));
        }

        /// <summary>Records GetPrayerRequestsAsync and its action.</summary>
        /// <param name="action">The list action.</param>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPrayerRequestsAsync(DefaultNumber action, PagedQueryDTO query)
        {
            LastAction = action;
            return Record(nameof(GetPrayerRequestsAsync), query);
        }

        /// <summary>Records GetConversationsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetConversationsAsync(PagedQueryDTO query)
        {
            return Record(nameof(GetConversationsAsync), query);
        }

        /// <summary>Records GetMessageRecipientsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMessageRecipientsAsync()
        {
            return Record(nameof(GetMessageRecipientsAsync), null);
        }

        /// <summary>Records GetConversationMessagesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetConversationMessagesAsync(ConversationMessageQueryDTO query)
        {
            return Record(nameof(GetConversationMessagesAsync), query);
        }

        /// <summary>Records GetNewsletterSubscriptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetNewsletterSubscriptionsAsync()
        {
            return Record(nameof(GetNewsletterSubscriptionsAsync));
        }

        /// <summary>Records AddPrayerRequestAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddPrayerRequestAsync(PrayerRequestDTO input)
        {
            return Record(nameof(AddPrayerRequestAsync), input);
        }

        /// <summary>Records StartConversationAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> StartConversationAsync(ConversationStartDTO input)
        {
            return Record(nameof(StartConversationAsync), input);
        }

        /// <summary>Records ReplyConversationAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ReplyConversationAsync(ConversationReplyDTO input)
        {
            return Record(nameof(ReplyConversationAsync), input);
        }

        /// <summary>Records AddAttachmentAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAttachmentAsync(ConversationAttachmentDTO input)
        {
            return Record(nameof(AddAttachmentAsync), input);
        }

        /// <summary>Records GetAttachmentAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAttachmentAsync(int id)
        {
            return Record(nameof(GetAttachmentAsync), id);
        }

        /// <summary>Records GetPastorPostsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPastorPostsAsync(PastorPostQueryDTO query)
        {
            return Record(nameof(GetPastorPostsAsync), query);
        }

        /// <summary>Records GetPastorPostSummaryAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPastorPostSummaryAsync()
        {
            return Record(nameof(GetPastorPostSummaryAsync), null);
        }

        /// <summary>Records AddPastorPostAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddPastorPostAsync(PastorPostDTO input)
        {
            return Record(nameof(AddPastorPostAsync), input);
        }

        /// <summary>Records DeletePastorPostAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeletePastorPostAsync(CommunicationIdDTO input)
        {
            return Record(nameof(DeletePastorPostAsync), input);
        }

        /// <summary>Records SavePreferencesAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SavePreferencesAsync(CommunicationPreferenceDTO input)
        {
            return Record(nameof(SavePreferencesAsync), input);
        }

        /// <summary>Records TogglePrayedAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> TogglePrayedAsync(CommunicationIdDTO input)
        {
            return Record(nameof(TogglePrayedAsync), input);
        }

        /// <summary>Records MarkConversationReadAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> MarkConversationReadAsync(CommunicationIdDTO input)
        {
            return Record(nameof(MarkConversationReadAsync), input);
        }

        /// <summary>Records SaveNewsletterSubscriptionAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveNewsletterSubscriptionAsync(NewsletterSubscriptionDTO input)
        {
            return Record(nameof(SaveNewsletterSubscriptionAsync), input);
        }

        /// <summary>Records UnsubscribeAllNewslettersAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UnsubscribeAllNewslettersAsync()
        {
            return Record(nameof(UnsubscribeAllNewslettersAsync));
        }
    }
}
