namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ICertificateRequestService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeCertificateRequestService: ICertificateRequestService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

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

        /// <summary>Records GetEntriesAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEntriesAsync()
        {
            return Record(nameof(GetEntriesAsync));
        }

        /// <summary>Records GetMyItemsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyItemsAsync(CertificateRequestQueryDTO query)
        {
            return Record(nameof(GetMyItemsAsync), query);
        }

        /// <summary>Records GetParishItemsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishItemsAsync(CertificateRequestQueryDTO query)
        {
            return Record(nameof(GetParishItemsAsync), query);
        }

        /// <summary>Records GetHistoryAsync.</summary>
        /// <param name="itemId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetHistoryAsync(int itemId)
        {
            return Record(nameof(GetHistoryAsync), itemId);
        }

        /// <summary>Records AddRequestAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddRequestAsync(CertificateRequestDTO input)
        {
            return Record(nameof(AddRequestAsync), input);
        }

        /// <summary>Records IssueTicketAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> IssueTicketAsync(CertificateItemDTO input)
        {
            return Record(nameof(IssueTicketAsync), input);
        }

        /// <summary>Records CancelItemAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CancelItemAsync(CertificateItemDTO input)
        {
            return Record(nameof(CancelItemAsync), input);
        }

        /// <summary>Records ApproveItemAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ApproveItemAsync(CertificateItemDecisionDTO input)
        {
            return Record(nameof(ApproveItemAsync), input);
        }

        /// <summary>Records RejectItemAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RejectItemAsync(CertificateItemReasonDTO input)
        {
            return Record(nameof(RejectItemAsync), input);
        }

        /// <summary>Records ReissueItemAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ReissueItemAsync(CertificateItemReasonDTO input)
        {
            return Record(nameof(ReissueItemAsync), input);
        }

        /// <summary>Records ReturnItemAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ReturnItemAsync(CertificateItemReasonDTO input)
        {
            return Record(nameof(ReturnItemAsync), input);
        }

        /// <summary>Records ResubmitItemAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ResubmitItemAsync(CertificateResubmitDTO input)
        {
            return Record(nameof(ResubmitItemAsync), input);
        }
    }
}
