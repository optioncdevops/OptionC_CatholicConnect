namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IFamilyTransferRequestService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeFamilyTransferRequestService: IFamilyTransferRequestService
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

        /// <summary>Records GetRequestsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRequestsAsync(FamilyTransferQueryDTO query)
        {
            return Record(nameof(GetRequestsAsync), query);
        }

        /// <summary>Records GetRequestAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRequestAsync(int id)
        {
            return Record(nameof(GetRequestAsync), id);
        }

        /// <summary>Records GetMyRequestsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyRequestsAsync()
        {
            return Record(nameof(GetMyRequestsAsync));
        }

        /// <summary>Records GetDestinationsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDestinationsAsync(FamilyTransferDestinationQueryDTO query)
        {
            return Record(nameof(GetDestinationsAsync), query);
        }

        /// <summary>Records GetFamilyHistoryAsync.</summary>
        /// <param name="familyId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFamilyHistoryAsync(int familyId)
        {
            return Record(nameof(GetFamilyHistoryAsync), familyId);
        }

        /// <summary>Records AddRequestAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddRequestAsync(FamilyTransferRequestDTO input)
        {
            return Record(nameof(AddRequestAsync), input);
        }

        /// <summary>Records AddMyRequestAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddMyRequestAsync(MyFamilyTransferRequestDTO input)
        {
            return Record(nameof(AddMyRequestAsync), input);
        }

        /// <summary>Records UpdateRequestAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateRequestAsync(FamilyTransferUpdateDTO input)
        {
            return Record(nameof(UpdateRequestAsync), input);
        }

        /// <summary>Records CancelRequestAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CancelRequestAsync(FamilyTransferItemDTO input)
        {
            return Record(nameof(CancelRequestAsync), input);
        }

        /// <summary>Records ApproveRequestAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ApproveRequestAsync(FamilyTransferDecisionDTO input)
        {
            return Record(nameof(ApproveRequestAsync), input);
        }

        /// <summary>Records ReturnRequestAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ReturnRequestAsync(FamilyTransferReasonDTO input)
        {
            return Record(nameof(ReturnRequestAsync), input);
        }

        /// <summary>Records RejectRequestAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RejectRequestAsync(FamilyTransferReasonDTO input)
        {
            return Record(nameof(RejectRequestAsync), input);
        }

        /// <summary>Records AcceptRequestAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AcceptRequestAsync(FamilyTransferDecisionDTO input)
        {
            return Record(nameof(AcceptRequestAsync), input);
        }
    }
}
