namespace CatholicConnect.Donor.Application.Tests.Services
{
    /// <summary>
    /// In-memory IFeedbackRepository: answers the configured outcome and rows, records every call and input, and can throw.
    /// </summary>
    public sealed class FakeFeedbackRepository: IFeedbackRepository
    {
        /// <summary>Gets or sets the outcome code of a save or a reply.</summary>
        public int Outcome { get; set; } = (int)FeedbackOutcome.Done;

        /// <summary>Gets or sets the events of the picker, or null for an organisation the caller may not use.</summary>
        public List<FeedbackEventResult>? Events { get; set; } = [new FeedbackEventResult { EventId = 27, EventName = "Retreat" }];

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last input received.</summary>
        public object? LastInput { get; private set; }

        /// <summary>Answers two organisations.</summary>
        /// <returns>The organisations.</returns>
        public Task<List<FeedbackOrganizationResult>> GetMyOrganizationsAsync()
        {
            Seen(nameof(GetMyOrganizationsAsync), null);
            return Task.FromResult(new List<FeedbackOrganizationResult> { new() { OrganizationId = 1040, OrganizationName = "A", TotalCount = 2, RespondedCount = 1 }, new() { OrganizationId = 1041, OrganizationName = "B" } });
        }

        /// <summary>Answers the configured events.</summary>
        /// <param name="key">The organisation.</param>
        /// <returns>The events, or null.</returns>
        public Task<List<FeedbackEventResult>?> GetEventsAsync(FeedbackOrganizationKeyDTO key)
        {
            Seen(nameof(GetEventsAsync), key);
            return Task.FromResult(Events);
        }

        /// <summary>Answers an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<MyFeedbackResult>> GetMineAsync(MyFeedbackQueryDTO query)
        {
            Seen(nameof(GetMineAsync), query);
            return Task.FromResult(new PagedResult<MyFeedbackResult>());
        }

        /// <summary>Answers an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<FeedbackDonorSummaryResult>> GetDonorSummaryAsync(FeedbackFilterQueryDTO query)
        {
            Seen(nameof(GetDonorSummaryAsync), query);
            return Task.FromResult(new PagedResult<FeedbackDonorSummaryResult>());
        }

        /// <summary>Answers an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<FeedbackListResult>> GetListAsync(FeedbackFilterQueryDTO query)
        {
            Seen(nameof(GetListAsync), query);
            return Task.FromResult(new PagedResult<FeedbackListResult>());
        }

        /// <summary>Answers one donor.</summary>
        /// <returns>The donors.</returns>
        public Task<List<FeedbackDonorResult>> GetDonorsAsync()
        {
            Seen(nameof(GetDonorsAsync), null);
            return Task.FromResult(new List<FeedbackDonorResult> { new() { DonorId = 7, DonorName = "Test Donor" } });
        }

        /// <summary>Answers the configured outcome with id 99 on Done.</summary>
        /// <param name="input">The feedback.</param>
        /// <returns>The outcome row.</returns>
        public Task<FeedbackSaveResult> SaveAsync(FeedbackDTO input)
        {
            Seen(nameof(SaveAsync), input);
            return Task.FromResult(new FeedbackSaveResult { Outcome = Outcome, FeedbackId = Outcome == (int)FeedbackOutcome.Done ? 99 : 0 });
        }

        /// <summary>Answers the configured outcome.</summary>
        /// <param name="input">The reply.</param>
        /// <returns>The outcome row.</returns>
        public Task<OutcomeResult> ReplyAsync(FeedbackReplyDTO input)
        {
            Seen(nameof(ReplyAsync), input);
            return Task.FromResult(new OutcomeResult { Outcome = Outcome });
        }

        /// <summary>Records a call and throws when configured.</summary>
        /// <param name="name">The method.</param>
        /// <param name="input">The input.</param>
        private void Seen(string name, object? input)
        {
            Calls.Add(name);
            LastInput = input;
            if (Throws)
            {
                throw new InvalidOperationException(name);
            }
        }
    }
}
