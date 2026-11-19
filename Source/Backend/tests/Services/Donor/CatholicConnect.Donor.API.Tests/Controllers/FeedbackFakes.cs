namespace CatholicConnect.Donor.API.Tests.Controllers
{
    /// <summary>
    /// Records the calls of FeedbackController and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeFeedbackService: RecordingFake, IFeedbackService
    {
        /// <summary>Records GetMyOrganizationsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyOrganizationsAsync()
        {
            return Record(nameof(GetMyOrganizationsAsync));
        }

        /// <summary>Records GetEventsAsync.</summary>
        /// <param name="key">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEventsAsync(FeedbackOrganizationKeyDTO key)
        {
            return Record(nameof(GetEventsAsync), key);
        }

        /// <summary>Records GetMineAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMineAsync(MyFeedbackQueryDTO query)
        {
            return Record(nameof(GetMineAsync), query);
        }

        /// <summary>Records GetDonorSummaryAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDonorSummaryAsync(FeedbackFilterQueryDTO query)
        {
            return Record(nameof(GetDonorSummaryAsync), query);
        }

        /// <summary>Records GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(FeedbackFilterQueryDTO query)
        {
            return Record(nameof(GetListAsync), query);
        }

        /// <summary>Records GetDonorsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDonorsAsync()
        {
            return Record(nameof(GetDonorsAsync));
        }

        /// <summary>Records SaveAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveAsync(FeedbackDTO input)
        {
            return Record(nameof(SaveAsync), input);
        }

        /// <summary>Records ReplyAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ReplyAsync(FeedbackReplyDTO input)
        {
            return Record(nameof(ReplyAsync), input);
        }
    }
}
