namespace CatholicConnect.Parish.Application.Tests.Services.CommunicationCenter
{
    /// <summary>
    /// Hand-written fake of ICommunicationCenterRepository: configured answers, a throw switch and a record of the calls.
    /// </summary>
    public sealed class FakeCommunicationCenterRepository: ICommunicationCenterRepository
    {
        /// <summary>Gets or sets the preferences answered by GetPreferencesAsync.</summary>
        public CommunicationPreferenceResult Preferences { get; set; } = new();

        /// <summary>Gets or sets the page answered by GetPrayerRequestsAsync.</summary>
        public PagedResult<PrayerRequestResult> PrayerPage { get; set; } = new();

        /// <summary>Gets or sets the page answered by GetConversationsAsync.</summary>
        public PagedResult<ConversationResult> ConversationPage { get; set; } = new();

        /// <summary>Gets or sets the page answered by GetConversationMessagesAsync.</summary>
        public PagedResult<ConversationMessageResult> MessagePage { get; set; } = new();

        /// <summary>Gets or sets the list answered by GetNewsletterSubscriptionsAsync.</summary>
        public IReadOnlyList<NewsletterSubscriptionResult> Newsletters { get; set; } = [];

        /// <summary>Gets or sets the outcome answered by every save.</summary>
        public CommunicationSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last argument received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the last list action received by GetPrayerRequestsAsync.</summary>
        public DefaultNumber? ReceivedAction { get; private set; }

        /// <summary>Records the call and returns the configured preferences.</summary>
        /// <returns>The configured preferences.</returns>
        public Task<CommunicationPreferenceResult> GetPreferencesAsync()
        {
            Record(null);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Preferences);
        }

        /// <summary>Records the action and query and returns the configured page.</summary>
        /// <param name="action">The list action.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<PrayerRequestResult>> GetPrayerRequestsAsync(DefaultNumber action, PagedQueryDTO query)
        {
            ReceivedAction = action;
            Record(query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(PrayerPage);
        }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<ConversationResult>> GetConversationsAsync(PagedQueryDTO query)
        {
            Record(query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ConversationPage);
        }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<ConversationMessageResult>> GetConversationMessagesAsync(ConversationMessageQueryDTO query)
        {
            Record(query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(MessagePage);
        }

        /// <summary>Records the call and returns the configured list.</summary>
        /// <returns>The configured list.</returns>
        public Task<IReadOnlyList<NewsletterSubscriptionResult>> GetNewsletterSubscriptionsAsync()
        {
            Record(null);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Newsletters);
        }

        /// <summary>Gets or sets the list answered by GetMessageRecipientsAsync.</summary>
        public IReadOnlyList<MessageRecipientResult> Recipients { get; set; } = [];

        /// <summary>Records the call and returns the configured recipients.</summary>
        /// <returns>The configured recipients.</returns>
        public Task<IReadOnlyList<MessageRecipientResult>> GetMessageRecipientsAsync()
        {
            Record(null);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Recipients);
        }

        /// <summary>Records the input and returns the configured outcome.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CommunicationSaveResult> AddPrayerRequestAsync(PrayerRequestDTO input)
        {
            return Save(input);
        }

        /// <summary>Records the input and returns the configured outcome.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CommunicationSaveResult> StartConversationAsync(ConversationStartDTO input)
        {
            return Save(input);
        }

        /// <summary>Records the input and returns the configured outcome.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CommunicationSaveResult> ReplyConversationAsync(ConversationReplyDTO input)
        {
            return Save(input);
        }

        /// <summary>Gets or sets the file answered by GetAttachmentFileAsync.</summary>
        public ConversationAttachmentFileResult? AttachmentFile { get; set; }

        /// <summary>Records the input and returns the configured outcome.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CommunicationSaveResult> AddAttachmentAsync(ConversationAttachmentRecordDTO input)
        {
            return Save(input);
        }

        /// <summary>Records the identifier and returns the configured file.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured file.</returns>
        public Task<ConversationAttachmentFileResult?> GetAttachmentFileAsync(int id)
        {
            Calls++;
            ReceivedArgument = id;
            if (Throws)
            {
                throw new InvalidOperationException("Repository failure.");
            }

            return Task.FromResult(AttachmentFile);
        }

        /// <summary>Records the input and returns the configured outcome.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CommunicationSaveResult> SavePreferencesAsync(CommunicationPreferenceDTO input)
        {
            return Save(input);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CommunicationSaveResult> TogglePrayedAsync(int id)
        {
            return Save(id);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CommunicationSaveResult> MarkConversationReadAsync(int id)
        {
            return Save(id);
        }

        /// <summary>Records the input and returns the configured outcome.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CommunicationSaveResult> SaveNewsletterSubscriptionAsync(NewsletterSubscriptionDTO input)
        {
            return Save(input);
        }

        /// <summary>Records the call and returns the configured outcome.</summary>
        /// <returns>The configured outcome.</returns>
        public Task<CommunicationSaveResult> UnsubscribeAllNewslettersAsync()
        {
            return Save(null);
        }

        /// <summary>Gets or sets the page answered by GetPastorPostsAsync.</summary>
        public PagedResult<PastorPostResult> PostPage { get; set; } = new();

        /// <summary>Gets or sets the summary answered by GetPastorPostSummaryAsync.</summary>
        public PastorPostSummaryResult PostSummary { get; set; } = new();

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<PastorPostResult>> GetPastorPostsAsync(PastorPostQueryDTO query)
        {
            Record(query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(PostPage);
        }

        /// <summary>Records the call and returns the configured summary.</summary>
        /// <returns>The configured summary.</returns>
        public Task<PastorPostSummaryResult> GetPastorPostSummaryAsync()
        {
            Record(null);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(PostSummary);
        }

        /// <summary>Records the input and returns the configured outcome.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CommunicationSaveResult> AddPastorPostAsync(PastorPostDTO input)
        {
            return Save(input);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CommunicationSaveResult> DeletePastorPostAsync(int id)
        {
            return Save(id);
        }

        /// <summary>Records a save and returns the configured outcome, or throws.</summary>
        /// <param name="argument">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CommunicationSaveResult> Save(object? argument)
        {
            Record(argument);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Counts a call and keeps its argument.</summary>
        /// <param name="argument">The argument.</param>
        public void Record(object? argument)
        {
            Calls++;
            ReceivedArgument = argument;
        }
    }
}
