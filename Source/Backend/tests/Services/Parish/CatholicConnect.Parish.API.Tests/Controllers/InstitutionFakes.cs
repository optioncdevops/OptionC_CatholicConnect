namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IInstitutionService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeInstitutionService: IInstitutionService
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

        /// <summary>Records GetInstitutionListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetInstitutionListAsync(InstitutionQueryDTO query)
        {
            return Record(nameof(GetInstitutionListAsync), query);
        }

        /// <summary>Records GetInstitutionByIdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetInstitutionByIdAsync(int id)
        {
            return Record(nameof(GetInstitutionByIdAsync), id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync));
        }

        /// <summary>Records AddInstitutionAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddInstitutionAsync(InstitutionDTO input)
        {
            return Record(nameof(AddInstitutionAsync), input);
        }

        /// <summary>Records UpdateInstitutionAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateInstitutionAsync(InstitutionUpdateDTO input)
        {
            return Record(nameof(UpdateInstitutionAsync), input);
        }

        /// <summary>Records DeleteInstitutionAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteInstitutionAsync(int id)
        {
            return Record(nameof(DeleteInstitutionAsync), id);
        }
    }

    /// <summary>
    /// Hand-written fake of IInstitutionMemberService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeInstitutionMemberService: IInstitutionMemberService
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

        /// <summary>Records GetMembersAsync.</summary>
        /// <param name="institutionId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMembersAsync(int institutionId)
        {
            return Record(nameof(GetMembersAsync), institutionId);
        }

        /// <summary>Records GetMemberByIdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMemberByIdAsync(int id)
        {
            return Record(nameof(GetMemberByIdAsync), id);
        }

        /// <summary>Records SearchPeopleAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SearchPeopleAsync(PersonSearchQueryDTO query)
        {
            return Record(nameof(SearchPeopleAsync), query);
        }

        /// <summary>Records AddMemberAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddMemberAsync(InstitutionMemberDTO input)
        {
            return Record(nameof(AddMemberAsync), input);
        }

        /// <summary>Records UpdateMemberAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateMemberAsync(InstitutionMemberUpdateDTO input)
        {
            return Record(nameof(UpdateMemberAsync), input);
        }

        /// <summary>Records DeleteMemberAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteMemberAsync(int id)
        {
            return Record(nameof(DeleteMemberAsync), id);
        }
    }
}
