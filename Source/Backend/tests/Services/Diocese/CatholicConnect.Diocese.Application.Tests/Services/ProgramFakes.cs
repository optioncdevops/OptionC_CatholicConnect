namespace CatholicConnect.Diocese.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IProgramRepository: answers with the configured values, counts the calls and can throw.
    /// </summary>
    public sealed class FakeProgramRepository: IProgramRepository
    {
        /// <summary>Gets or sets the program answered by GetProgramByIdAsync.</summary>
        public ProgramResult? Program { get; set; }

        /// <summary>Gets or sets the value answered by AddProgramAsync (new id or negative status).</summary>
        public int AddResult { get; set; } = 1;

        /// <summary>Gets or sets the status answered by UpdateProgramAsync and DeleteProgramAsync.</summary>
        public ProgramSaveStatus Status { get; set; } = ProgramSaveStatus.Done;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Returns an empty page with the query's paging.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<ProgramSummaryResult>> GetProgramListAsync(ProgramQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<ProgramSummaryResult> { PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Returns the configured program.</summary>
        /// <param name="id">Ignored.</param>
        /// <returns>The configured program.</returns>
        public Task<ProgramResult?> GetProgramByIdAsync(int id)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Program);
        }

        /// <summary>Returns the configured add result.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>The configured add result.</returns>
        public Task<int> AddProgramAsync(ProgramDTO input)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(AddResult);
        }

        /// <summary>Returns the configured status.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>The configured status.</returns>
        public Task<ProgramSaveStatus> UpdateProgramAsync(ProgramUpdateDTO input)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Status);
        }

        /// <summary>Returns the configured status.</summary>
        /// <param name="id">Ignored.</param>
        /// <returns>The configured status.</returns>
        public Task<ProgramSaveStatus> DeleteProgramAsync(int id)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Status);
        }
    }
}
