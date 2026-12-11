namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IHouseholdService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeHouseholdService: IHouseholdService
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

        /// <summary>Records GetHouseholdsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetHouseholdsAsync(HouseholdQueryDTO query)
        {
            return Record(nameof(GetHouseholdsAsync), query);
        }

        /// <summary>Records GetHouseholdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetHouseholdAsync(int id)
        {
            return Record(nameof(GetHouseholdAsync), id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync));
        }

        /// <summary>Records GetFamilyChoicesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFamilyChoicesAsync(HouseholdFamilyChoiceQueryDTO query)
        {
            return Record(nameof(GetFamilyChoicesAsync), query);
        }

        /// <summary>Records GetHeadCandidatesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetHeadCandidatesAsync(HouseholdHeadCandidateQueryDTO query)
        {
            return Record(nameof(GetHeadCandidatesAsync), query);
        }

        /// <summary>Records AddHouseholdAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddHouseholdAsync(HouseholdDTO input)
        {
            return Record(nameof(AddHouseholdAsync), input);
        }

        /// <summary>Records UpdateHouseholdAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateHouseholdAsync(HouseholdUpdateDTO input)
        {
            return Record(nameof(UpdateHouseholdAsync), input);
        }

        /// <summary>Records DeleteHouseholdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteHouseholdAsync(int id)
        {
            return Record(nameof(DeleteHouseholdAsync), id);
        }

        /// <summary>Records AssociateFamilyAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AssociateFamilyAsync(HouseholdFamilyDTO input)
        {
            return Record(nameof(AssociateFamilyAsync), input);
        }

        /// <summary>Records RemoveFamilyAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RemoveFamilyAsync(HouseholdFamilyRemoveDTO input)
        {
            return Record(nameof(RemoveFamilyAsync), input);
        }

        /// <summary>Records ChangeHeadAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ChangeHeadAsync(HouseholdHeadChangeDTO input)
        {
            return Record(nameof(ChangeHeadAsync), input);
        }

        /// <summary>Records SetStatusAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetStatusAsync(HouseholdStatusDTO input)
        {
            return Record(nameof(SetStatusAsync), input);
        }
    }
}
