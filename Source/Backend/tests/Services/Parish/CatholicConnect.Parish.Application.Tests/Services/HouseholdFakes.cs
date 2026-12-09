namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IHouseholdRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeHouseholdRepository: IHouseholdRepository
    {
        /// <summary>Gets or sets the value answered by GetHouseholdsAsync.</summary>
        public PagedResult<HouseholdListResult> Households { get; set; } = new();

        /// <summary>Gets or sets the value answered by GetHouseholdAsync.</summary>
        public HouseholdDetailResult? Detail { get; set; }

        /// <summary>Gets or sets the value answered by GetOptionsAsync.</summary>
        public HouseholdOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the value answered by GetFamilyChoicesAsync.</summary>
        public PagedResult<HouseholdFamilyChoiceResult> FamilyChoices { get; set; } = new();

        /// <summary>Gets or sets the value answered by GetHeadCandidatesAsync.</summary>
        public List<HouseholdHeadCandidateResult> Candidates { get; set; } = [];

        /// <summary>Gets or sets the outcome answered by every write.</summary>
        public HouseholdSaveResult Outcome { get; set; } = new() { Result = 1, Id = 5 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last identifier, query or form received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records a call and returns the value, or throws when configured to.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="argument">The argument received.</param>
        /// <param name="value">The value to answer.</param>
        /// <returns>The value.</returns>
        public Task<T> Answer<T>(object? argument, T value)
        {
            Calls++;
            ReceivedArgument = argument;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(value);
        }

        /// <summary>Records the call of GetHouseholdsAsync and returns the configured page.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<HouseholdListResult>> GetHouseholdsAsync(HouseholdQueryDTO query)
        {
            return Answer(query, Households);
        }

        /// <summary>Records the call of GetHouseholdAsync and returns the configured details.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured details.</returns>
        public Task<HouseholdDetailResult?> GetHouseholdAsync(int id)
        {
            return Answer(id, Detail);
        }

        /// <summary>Records the call of GetOptionsAsync and returns the configured lists.</summary>
        /// <returns>The configured lists.</returns>
        public Task<HouseholdOptionsResult> GetOptionsAsync()
        {
            return Answer(null, Options);
        }

        /// <summary>Records the call of GetFamilyChoicesAsync and returns the configured page.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<HouseholdFamilyChoiceResult>> GetFamilyChoicesAsync(HouseholdFamilyChoiceQueryDTO query)
        {
            return Answer(query, FamilyChoices);
        }

        /// <summary>Records the call of GetHeadCandidatesAsync and returns the configured members.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured members.</returns>
        public Task<List<HouseholdHeadCandidateResult>> GetHeadCandidatesAsync(HouseholdHeadCandidateQueryDTO query)
        {
            return Answer(query, Candidates);
        }

        /// <summary>Records the call of AddHouseholdAsync and returns the configured outcome.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<HouseholdSaveResult> AddHouseholdAsync(HouseholdDTO input)
        {
            return Answer(input, Outcome);
        }

        /// <summary>Records the call of UpdateHouseholdAsync and returns the configured outcome.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<HouseholdSaveResult> UpdateHouseholdAsync(HouseholdUpdateDTO input)
        {
            return Answer(input, Outcome);
        }

        /// <summary>Records the call of DeleteHouseholdAsync and returns the configured outcome.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<HouseholdSaveResult> DeleteHouseholdAsync(int id)
        {
            return Answer(id, Outcome);
        }

        /// <summary>Records the call of AssociateFamilyAsync and returns the configured outcome.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<HouseholdSaveResult> AssociateFamilyAsync(HouseholdFamilyDTO input)
        {
            return Answer(input, Outcome);
        }

        /// <summary>Records the call of RemoveFamilyAsync and returns the configured outcome.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<HouseholdSaveResult> RemoveFamilyAsync(HouseholdFamilyRemoveDTO input)
        {
            return Answer(input, Outcome);
        }

        /// <summary>Records the call of ChangeHeadAsync and returns the configured outcome.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<HouseholdSaveResult> ChangeHeadAsync(HouseholdHeadChangeDTO input)
        {
            return Answer(input, Outcome);
        }

        /// <summary>Records the call of SetStatusAsync and returns the configured outcome.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<HouseholdSaveResult> SetStatusAsync(HouseholdStatusDTO input)
        {
            return Answer(input, Outcome);
        }
    }
}
