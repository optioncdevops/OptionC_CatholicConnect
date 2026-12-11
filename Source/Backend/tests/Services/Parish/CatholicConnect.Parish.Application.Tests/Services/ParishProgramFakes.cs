namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IParishProgramRepository: configured answers, a throw switch and a record of the calls.
    /// </summary>
    public sealed class FakeParishProgramRepository: IParishProgramRepository
    {
        /// <summary>Gets or sets the page answered by GetListAsync.</summary>
        public PagedResult<ParishProgramListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the program answered by GetByIdAsync.</summary>
        public ParishProgramResult? Program { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public ParishProgramSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<ParishProgramListResult>> GetListAsync(ParishProgramQueryDTO query)
        {
            Record(nameof(GetListAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured program.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured program.</returns>
        public Task<ParishProgramResult?> GetByIdAsync(int id)
        {
            Record(nameof(GetByIdAsync), id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Program);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ParishProgramSaveResult> AddAsync(ParishProgramDTO input)
        {
            Record(nameof(AddAsync), input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ParishProgramSaveResult> UpdateAsync(ParishProgramUpdateDTO input)
        {
            Record(nameof(UpdateAsync), input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ParishProgramSaveResult> DeleteAsync(int id)
        {
            Record(nameof(DeleteAsync), id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records a call.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        public void Record(string name, object? argument)
        {
            Calls.Add(name);
            ReceivedArgument = argument;
        }
    }
}
