namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IFamilyFormationRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeFamilyFormationRepository: IFamilyFormationRepository
    {
        /// <summary>Gets or sets the page answered by GetRequestsAsync.</summary>
        public PagedResult<FamilyFormationListResult> Requests { get; set; } = new();

        /// <summary>Gets or sets the details answered by GetRequestAsync.</summary>
        public FamilyFormationDetailResult? Detail { get; set; }

        /// <summary>Gets or sets the page answered by GetCandidatesAsync.</summary>
        public PagedResult<FamilyFormationCandidateResult> Candidates { get; set; } = new();

        /// <summary>Gets or sets the page answered by GetPartnerCandidatesAsync.</summary>
        public PagedResult<FamilyFormationCandidateResult> PartnerCandidates { get; set; } = new();

        /// <summary>Gets or sets the page answered by GetParishesAsync.</summary>
        public PagedResult<FamilyFormationParishResult> Parishes { get; set; } = new();

        /// <summary>Gets or sets the page answered by GetHouseholdsAsync.</summary>
        public PagedResult<FamilyFormationHouseholdResult> Households { get; set; } = new();

        /// <summary>Gets or sets the formations answered by GetFamilyFormationsAsync.</summary>
        public List<FamilyFormationListResult> Formations { get; set; } = [];

        /// <summary>Gets or sets the lists answered by GetOptionsAsync.</summary>
        public FamilyFormationOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by every write.</summary>
        public FamilyFormationSaveResult Outcome { get; set; } = new() { Result = 1, Id = 5 };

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
        public Task<PagedResult<FamilyFormationListResult>> GetRequestsAsync(FamilyFormationQueryDTO query)
        {
            return Answer(nameof(GetRequestsAsync), query, Requests);
        }

        /// <summary>Records GetRequestAsync and returns the configured value.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured value.</returns>
        public Task<FamilyFormationDetailResult?> GetRequestAsync(int id)
        {
            return Answer(nameof(GetRequestAsync), id, Detail);
        }

        /// <summary>Records GetCandidatesAsync and returns the configured value.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured value.</returns>
        public Task<PagedResult<FamilyFormationCandidateResult>> GetCandidatesAsync(FamilyFormationPickerQueryDTO query)
        {
            return Answer(nameof(GetCandidatesAsync), query, Candidates);
        }

        /// <summary>Records GetPartnerCandidatesAsync and returns the configured value.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured value.</returns>
        public Task<PagedResult<FamilyFormationCandidateResult>> GetPartnerCandidatesAsync(FamilyFormationPartnerCandidateQueryDTO query)
        {
            return Answer(nameof(GetPartnerCandidatesAsync), query, PartnerCandidates);
        }

        /// <summary>Records GetParishesAsync and returns the configured value.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured value.</returns>
        public Task<PagedResult<FamilyFormationParishResult>> GetParishesAsync(FamilyFormationPickerQueryDTO query)
        {
            return Answer(nameof(GetParishesAsync), query, Parishes);
        }

        /// <summary>Records GetHouseholdsAsync and returns the configured value.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured value.</returns>
        public Task<PagedResult<FamilyFormationHouseholdResult>> GetHouseholdsAsync(FamilyFormationPickerQueryDTO query)
        {
            return Answer(nameof(GetHouseholdsAsync), query, Households);
        }

        /// <summary>Records GetFamilyFormationsAsync and returns the configured value.</summary>
        /// <param name="familyId">The argument.</param>
        /// <returns>The configured value.</returns>
        public Task<List<FamilyFormationListResult>> GetFamilyFormationsAsync(int familyId)
        {
            return Answer(nameof(GetFamilyFormationsAsync), familyId, Formations);
        }

        /// <summary>Records GetOptionsAsync and returns the configured value.</summary>
        /// <returns>The configured value.</returns>
        public Task<FamilyFormationOptionsResult> GetOptionsAsync()
        {
            return Answer(nameof(GetOptionsAsync), null, Options);
        }

        /// <summary>Records AddRequestAsync and returns the configured value.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured value.</returns>
        public Task<FamilyFormationSaveResult> AddRequestAsync(FamilyFormationDTO input)
        {
            return Answer(nameof(AddRequestAsync), input, Outcome);
        }

        /// <summary>Records CancelRequestAsync and returns the configured value.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured value.</returns>
        public Task<FamilyFormationSaveResult> CancelRequestAsync(int id)
        {
            return Answer(nameof(CancelRequestAsync), id, Outcome);
        }

        /// <summary>Records ApproveRequestAsync and returns the configured value.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured value.</returns>
        public Task<FamilyFormationSaveResult> ApproveRequestAsync(FamilyFormationApprovalDTO input)
        {
            return Answer(nameof(ApproveRequestAsync), input, Outcome);
        }

        /// <summary>Records RejectRequestAsync and returns the configured value.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured value.</returns>
        public Task<FamilyFormationSaveResult> RejectRequestAsync(FamilyFormationRejectDTO input)
        {
            return Answer(nameof(RejectRequestAsync), input, Outcome);
        }
    }
}
