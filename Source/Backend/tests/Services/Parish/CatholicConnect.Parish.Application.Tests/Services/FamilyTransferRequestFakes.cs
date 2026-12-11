namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IFamilyTransferRequestRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeFamilyTransferRequestRepository: IFamilyTransferRequestRepository
    {
        /// <summary>Gets or sets the page answered by GetRequestsAsync.</summary>
        public PagedResult<FamilyTransferListResult> Requests { get; set; } = new();

        /// <summary>Gets or sets the details answered by GetRequestAsync.</summary>
        public FamilyTransferDetailResult? Detail { get; set; }

        /// <summary>Gets or sets the requests answered by GetMyRequestsAsync.</summary>
        public List<MyFamilyTransferResult> MyRequests { get; set; } = [];

        /// <summary>Gets or sets the page answered by GetDestinationsAsync.</summary>
        public PagedResult<FamilyTransferDestinationResult> Destinations { get; set; } = new();

        /// <summary>Gets or sets the movements answered by GetFamilyHistoryAsync.</summary>
        public List<FamilyTransferRecordResult> History { get; set; } = [];

        /// <summary>Gets or sets the outcome answered by every write.</summary>
        public FamilyTransferSaveResult Outcome { get; set; } = new() { Result = 1, Id = 5 };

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

        /// <summary>Records GetRequestsAsync and returns the configured value.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured value.</returns>
        public Task<PagedResult<FamilyTransferListResult>> GetRequestsAsync(FamilyTransferQueryDTO query)
        {
            return Answer(nameof(GetRequestsAsync), query, Requests);
        }

        /// <summary>Records GetRequestAsync and returns the configured value.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured value.</returns>
        public Task<FamilyTransferDetailResult?> GetRequestAsync(int id)
        {
            return Answer(nameof(GetRequestAsync), id, Detail);
        }

        /// <summary>Records GetMyRequestsAsync and returns the configured value.</summary>
        /// <returns>The configured value.</returns>
        public Task<List<MyFamilyTransferResult>> GetMyRequestsAsync()
        {
            return Answer(nameof(GetMyRequestsAsync), null, MyRequests);
        }

        /// <summary>Records GetDestinationsAsync and returns the configured value.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured value.</returns>
        public Task<PagedResult<FamilyTransferDestinationResult>> GetDestinationsAsync(FamilyTransferDestinationQueryDTO query)
        {
            return Answer(nameof(GetDestinationsAsync), query, Destinations);
        }

        /// <summary>Records GetFamilyHistoryAsync and returns the configured value.</summary>
        /// <param name="familyId">The argument.</param>
        /// <returns>The configured value.</returns>
        public Task<List<FamilyTransferRecordResult>> GetFamilyHistoryAsync(int familyId)
        {
            return Answer(nameof(GetFamilyHistoryAsync), familyId, History);
        }

        /// <summary>Records AddRequestAsync and returns the configured value.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured value.</returns>
        public Task<FamilyTransferSaveResult> AddRequestAsync(FamilyTransferRequestDTO input)
        {
            return Answer(nameof(AddRequestAsync), input, Outcome);
        }

        /// <summary>Records AddMyRequestAsync and returns the configured value.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured value.</returns>
        public Task<FamilyTransferSaveResult> AddMyRequestAsync(MyFamilyTransferRequestDTO input)
        {
            return Answer(nameof(AddMyRequestAsync), input, Outcome);
        }

        /// <summary>Records UpdateRequestAsync and returns the configured value.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured value.</returns>
        public Task<FamilyTransferSaveResult> UpdateRequestAsync(FamilyTransferUpdateDTO input)
        {
            return Answer(nameof(UpdateRequestAsync), input, Outcome);
        }

        /// <summary>Records CancelRequestAsync and returns the configured value.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured value.</returns>
        public Task<FamilyTransferSaveResult> CancelRequestAsync(int id)
        {
            return Answer(nameof(CancelRequestAsync), id, Outcome);
        }

        /// <summary>Records ApproveRequestAsync and returns the configured value.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured value.</returns>
        public Task<FamilyTransferSaveResult> ApproveRequestAsync(FamilyTransferDecisionDTO input)
        {
            return Answer(nameof(ApproveRequestAsync), input, Outcome);
        }

        /// <summary>Records ReturnRequestAsync and returns the configured value.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured value.</returns>
        public Task<FamilyTransferSaveResult> ReturnRequestAsync(FamilyTransferReasonDTO input)
        {
            return Answer(nameof(ReturnRequestAsync), input, Outcome);
        }

        /// <summary>Records RejectRequestAsync and returns the configured value.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured value.</returns>
        public Task<FamilyTransferSaveResult> RejectRequestAsync(FamilyTransferReasonDTO input)
        {
            return Answer(nameof(RejectRequestAsync), input, Outcome);
        }

        /// <summary>Records AcceptRequestAsync and returns the configured value.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured value.</returns>
        public Task<FamilyTransferSaveResult> AcceptRequestAsync(FamilyTransferDecisionDTO input)
        {
            return Answer(nameof(AcceptRequestAsync), input, Outcome);
        }
    }
}
