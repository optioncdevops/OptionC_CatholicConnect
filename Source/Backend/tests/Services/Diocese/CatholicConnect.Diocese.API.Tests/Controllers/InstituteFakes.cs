namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IInstituteService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeInstituteService: IInstituteService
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

        /// <summary>Records GetInstituteListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetInstituteListAsync(InstituteQueryDTO query)
        {
            return Record(nameof(GetInstituteListAsync), query);
        }

        /// <summary>Records GetInstituteByIdAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetInstituteByIdAsync(int id)
        {
            return Record(nameof(GetInstituteByIdAsync), id);
        }

        /// <summary>Records AddInstituteAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddInstituteAsync(InstituteDTO input)
        {
            return Record(nameof(AddInstituteAsync), input);
        }

        /// <summary>Records UpdateInstituteAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateInstituteAsync(InstituteUpdateDTO input)
        {
            return Record(nameof(UpdateInstituteAsync), input);
        }

        /// <summary>Records DeleteInstituteAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteInstituteAsync(int id)
        {
            return Record(nameof(DeleteInstituteAsync), id);
        }
    }
}
