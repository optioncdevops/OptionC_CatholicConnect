namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IMinistryService: every method answers with the same configured ResultArgs and records its name, kind and argument.
    /// </summary>
    public sealed class FakeMinistryService: IMinistryService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the kind of the last call, or null for a call without a kind.</summary>
        public MinistryKind? LastKind { get; private set; }

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="kind">The kind, or null.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, MinistryKind? kind, object? argument = null)
        {
            Calls.Add(name);
            LastKind = kind;
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetMinistriesAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMinistriesAsync(MinistryKind kind, MinistryQueryDTO query)
        {
            return Record(nameof(GetMinistriesAsync), kind, query);
        }

        /// <summary>Records GetMinistryAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMinistryAsync(MinistryKind kind, int id)
        {
            return Record(nameof(GetMinistryAsync), kind, id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync(MinistryKind kind)
        {
            return Record(nameof(GetOptionsAsync), kind);
        }

        /// <summary>Records AddMinistryAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddMinistryAsync(MinistryKind kind, MinistryDTO input)
        {
            return Record(nameof(AddMinistryAsync), kind, input);
        }

        /// <summary>Records UpdateMinistryAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateMinistryAsync(MinistryKind kind, MinistryUpdateDTO input)
        {
            return Record(nameof(UpdateMinistryAsync), kind, input);
        }

        /// <summary>Records DeleteMinistryAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteMinistryAsync(MinistryKind kind, int id)
        {
            return Record(nameof(DeleteMinistryAsync), kind, id);
        }

        /// <summary>Records GetMembersAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMembersAsync(MinistryKind kind, MinistryMemberQueryDTO query)
        {
            return Record(nameof(GetMembersAsync), kind, query);
        }

        /// <summary>Records GetMemberAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMemberAsync(MinistryKind kind, int id)
        {
            return Record(nameof(GetMemberAsync), kind, id);
        }

        /// <summary>Records SearchPeopleAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SearchPeopleAsync(PersonSearchQueryDTO query)
        {
            return Record(nameof(SearchPeopleAsync), null, query);
        }

        /// <summary>Records AddMemberAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddMemberAsync(MinistryKind kind, MinistryMemberDTO input)
        {
            return Record(nameof(AddMemberAsync), kind, input);
        }

        /// <summary>Records UpdateMemberAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateMemberAsync(MinistryKind kind, MinistryMemberUpdateDTO input)
        {
            return Record(nameof(UpdateMemberAsync), kind, input);
        }

        /// <summary>Records DeleteMemberAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteMemberAsync(MinistryKind kind, int id)
        {
            return Record(nameof(DeleteMemberAsync), kind, id);
        }
    }
}
