namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IFamilyFormationService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeFamilyFormationService: IFamilyFormationService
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
        public Task<ResultArgs> GetRequestsAsync(FamilyFormationQueryDTO query)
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

        /// <summary>Records GetCandidatesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCandidatesAsync(FamilyFormationPickerQueryDTO query)
        {
            return Record(nameof(GetCandidatesAsync), query);
        }

        /// <summary>Records GetPartnerCandidatesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPartnerCandidatesAsync(FamilyFormationPartnerCandidateQueryDTO query)
        {
            return Record(nameof(GetPartnerCandidatesAsync), query);
        }

        /// <summary>Records GetParishesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishesAsync(FamilyFormationPickerQueryDTO query)
        {
            return Record(nameof(GetParishesAsync), query);
        }

        /// <summary>Records GetHouseholdsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetHouseholdsAsync(FamilyFormationPickerQueryDTO query)
        {
            return Record(nameof(GetHouseholdsAsync), query);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync));
        }

        /// <summary>Records GetFamilyFormationsAsync.</summary>
        /// <param name="familyId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFamilyFormationsAsync(int familyId)
        {
            return Record(nameof(GetFamilyFormationsAsync), familyId);
        }

        /// <summary>Records AddRequestAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddRequestAsync(FamilyFormationDTO input)
        {
            return Record(nameof(AddRequestAsync), input);
        }

        /// <summary>Records CancelRequestAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CancelRequestAsync(FamilyFormationItemDTO input)
        {
            return Record(nameof(CancelRequestAsync), input);
        }

        /// <summary>Records ApproveRequestAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ApproveRequestAsync(FamilyFormationApprovalDTO input)
        {
            return Record(nameof(ApproveRequestAsync), input);
        }

        /// <summary>Records RejectRequestAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RejectRequestAsync(FamilyFormationRejectDTO input)
        {
            return Record(nameof(RejectRequestAsync), input);
        }
    }
}
