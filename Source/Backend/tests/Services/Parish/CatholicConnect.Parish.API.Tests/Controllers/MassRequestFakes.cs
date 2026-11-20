namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IMassRequestService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeMassRequestService: IMassRequestService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received, or null for the reads that take none.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetMassRequestsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMassRequestsAsync(MassRequestQueryDTO query)
        {
            return Record(nameof(GetMassRequestsAsync), query);
        }

        /// <summary>Records GetMassRequestAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMassRequestAsync(int id)
        {
            return Record(nameof(GetMassRequestAsync), id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync), null);
        }

        /// <summary>Records SearchMembersAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SearchMembersAsync(MassRequestMemberQueryDTO query)
        {
            return Record(nameof(SearchMembersAsync), query);
        }

        /// <summary>Records GetReportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetReportAsync(MassRequestQueryDTO query)
        {
            return Record(nameof(GetReportAsync), query);
        }

        /// <summary>Records PrintReportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PrintReportAsync(MassRequestQueryDTO query)
        {
            return Record(nameof(PrintReportAsync), query);
        }

        /// <summary>Records ExportReportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportReportAsync(MassRequestQueryDTO query)
        {
            return Record(nameof(ExportReportAsync), query);
        }

        /// <summary>Records AddMassRequestAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddMassRequestAsync(MassRequestDTO input)
        {
            return Record(nameof(AddMassRequestAsync), input);
        }

        /// <summary>Records UpdateMassRequestAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateMassRequestAsync(MassRequestUpdateDTO input)
        {
            return Record(nameof(UpdateMassRequestAsync), input);
        }

        /// <summary>Records ApproveMassRequestAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ApproveMassRequestAsync(MassRequestApproveDTO input)
        {
            return Record(nameof(ApproveMassRequestAsync), input);
        }

        /// <summary>Records RejectMassRequestAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RejectMassRequestAsync(MassRequestRejectDTO input)
        {
            return Record(nameof(RejectMassRequestAsync), input);
        }

        /// <summary>Records DeleteMassRequestAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteMassRequestAsync(int id)
        {
            return Record(nameof(DeleteMassRequestAsync), id);
        }
    }
}
