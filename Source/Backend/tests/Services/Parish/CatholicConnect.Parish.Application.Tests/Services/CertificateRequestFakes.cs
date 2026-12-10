namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ICertificateRequestRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeCertificateRequestRepository: ICertificateRequestRepository
    {
        /// <summary>Gets or sets the value answered by GetEntriesAsync.</summary>
        public List<CertificateEntryResult> Entries { get; set; } = [];

        /// <summary>Gets or sets the value answered by GetMyItemsAsync and GetParishItemsAsync.</summary>
        public PagedResult<CertificateItemResult> Items { get; set; } = new();

        /// <summary>Gets or sets the value answered by GetHistoryAsync.</summary>
        public List<CertificateHistoryResult> History { get; set; } = [new CertificateHistoryResult { Id = 1, Action = 1 }];

        /// <summary>Gets or sets the outcome answered by every write.</summary>
        public CertificateRequestSaveResult Outcome { get; set; } = new() { Result = 1, Id = 5 };

        /// <summary>Gets or sets the outcome answered by IssueTicketAsync.</summary>
        public CertificateTicketResult Ticket { get; set; } = new() { Result = 1, TicketId = Guid.NewGuid(), Kind = 1, TemplateCode = "Standard" };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the name of the last method called.</summary>
        public string? LastMethod { get; private set; }

        /// <summary>Gets the last identifier, query or form received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records a call and returns the value, or throws when configured to.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="method">The method called.</param>
        /// <param name="argument">The argument received.</param>
        /// <param name="value">The value to answer.</param>
        /// <returns>The value.</returns>
        public Task<T> Answer<T>(string method, object? argument, T value)
        {
            Calls++;
            LastMethod = method;
            ReceivedArgument = argument;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(value);
        }

        /// <summary>Records GetEntriesAsync and returns the configured entries.</summary>
        /// <returns>The configured entries.</returns>
        public Task<List<CertificateEntryResult>> GetEntriesAsync()
        {
            return Answer(nameof(GetEntriesAsync), null, Entries);
        }

        /// <summary>Records GetMyItemsAsync and returns the configured page.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<CertificateItemResult>> GetMyItemsAsync(CertificateRequestQueryDTO query)
        {
            return Answer(nameof(GetMyItemsAsync), query, Items);
        }

        /// <summary>Records GetParishItemsAsync and returns the configured page.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<CertificateItemResult>> GetParishItemsAsync(CertificateRequestQueryDTO query)
        {
            return Answer(nameof(GetParishItemsAsync), query, Items);
        }

        /// <summary>Records GetHistoryAsync and returns the configured history.</summary>
        /// <param name="itemId">The argument.</param>
        /// <returns>The configured history.</returns>
        public Task<List<CertificateHistoryResult>> GetHistoryAsync(int itemId)
        {
            return Answer(nameof(GetHistoryAsync), itemId, History);
        }

        /// <summary>Records AddRequestAsync and returns the configured outcome.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CertificateRequestSaveResult> AddRequestAsync(CertificateRequestDTO input)
        {
            return Answer(nameof(AddRequestAsync), input, Outcome);
        }

        /// <summary>Records IssueTicketAsync and returns the configured ticket.</summary>
        /// <param name="itemId">The argument.</param>
        /// <returns>The configured ticket.</returns>
        public Task<CertificateTicketResult> IssueTicketAsync(int itemId)
        {
            return Answer(nameof(IssueTicketAsync), itemId, Ticket);
        }

        /// <summary>Records CancelItemAsync and returns the configured outcome.</summary>
        /// <param name="itemId">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CertificateRequestSaveResult> CancelItemAsync(int itemId)
        {
            return Answer(nameof(CancelItemAsync), itemId, Outcome);
        }

        /// <summary>Records ApproveItemAsync and returns the configured outcome.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CertificateRequestSaveResult> ApproveItemAsync(CertificateItemDecisionDTO input)
        {
            return Answer(nameof(ApproveItemAsync), input, Outcome);
        }

        /// <summary>Records RejectItemAsync and returns the configured outcome.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CertificateRequestSaveResult> RejectItemAsync(CertificateItemReasonDTO input)
        {
            return Answer(nameof(RejectItemAsync), input, Outcome);
        }

        /// <summary>Records ReissueItemAsync and returns the configured outcome.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CertificateRequestSaveResult> ReissueItemAsync(CertificateItemReasonDTO input)
        {
            return Answer(nameof(ReissueItemAsync), input, Outcome);
        }

        /// <summary>Records ReturnItemAsync and returns the configured outcome.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CertificateRequestSaveResult> ReturnItemAsync(CertificateItemReasonDTO input)
        {
            return Answer(nameof(ReturnItemAsync), input, Outcome);
        }

        /// <summary>Records ResubmitItemAsync and returns the configured outcome.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CertificateRequestSaveResult> ResubmitItemAsync(CertificateResubmitDTO input)
        {
            return Answer(nameof(ResubmitItemAsync), input, Outcome);
        }
    }
}
