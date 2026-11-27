namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IBaseCommunityService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeBaseCommunityService: IBaseCommunityService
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
        public Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetBaseCommunitiesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetBaseCommunitiesAsync(BaseCommunityQueryDTO query)
        {
            return Record(nameof(GetBaseCommunitiesAsync), query);
        }

        /// <summary>Records GetBaseCommunityAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetBaseCommunityAsync(int id)
        {
            return Record(nameof(GetBaseCommunityAsync), id);
        }

        /// <summary>Records GetFamiliesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFamiliesAsync(BaseCommunityFamilyQueryDTO query)
        {
            return Record(nameof(GetFamiliesAsync), query);
        }

        /// <summary>Records GetMembersAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMembersAsync(BaseCommunityMemberQueryDTO query)
        {
            return Record(nameof(GetMembersAsync), query);
        }

        /// <summary>Records GetPresidentsAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPresidentsAsync(int id)
        {
            return Record(nameof(GetPresidentsAsync), id);
        }

        /// <summary>Records AddBaseCommunityAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddBaseCommunityAsync(BaseCommunityDTO input)
        {
            return Record(nameof(AddBaseCommunityAsync), input);
        }

        /// <summary>Records UpdateBaseCommunityAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateBaseCommunityAsync(BaseCommunityUpdateDTO input)
        {
            return Record(nameof(UpdateBaseCommunityAsync), input);
        }

        /// <summary>Records DeleteBaseCommunityAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteBaseCommunityAsync(int id)
        {
            return Record(nameof(DeleteBaseCommunityAsync), id);
        }
    }

    /// <summary>
    /// Hand-written fake of IParishProgramService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeParishProgramService: IParishProgramService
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
        public Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetProgramsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetProgramsAsync(ParishProgramQueryDTO query)
        {
            return Record(nameof(GetProgramsAsync), query);
        }

        /// <summary>Records GetProgramAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetProgramAsync(int id)
        {
            return Record(nameof(GetProgramAsync), id);
        }

        /// <summary>Records AddProgramAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddProgramAsync(ParishProgramDTO input)
        {
            return Record(nameof(AddProgramAsync), input);
        }

        /// <summary>Records UpdateProgramAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateProgramAsync(ParishProgramUpdateDTO input)
        {
            return Record(nameof(UpdateProgramAsync), input);
        }

        /// <summary>Records DeleteProgramAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteProgramAsync(int id)
        {
            return Record(nameof(DeleteProgramAsync), id);
        }
    }
}
