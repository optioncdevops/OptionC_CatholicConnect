namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IProgramService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeProgramService: RecordingFake, IProgramService
    {
        /// <summary>Records GetProgramListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetProgramListAsync(ProgramQueryDTO query)
        {
            return Record(nameof(GetProgramListAsync), query);
        }

        /// <summary>Records GetProgramByIdAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetProgramByIdAsync(int id)
        {
            return Record(nameof(GetProgramByIdAsync), id);
        }

        /// <summary>Records AddProgramAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddProgramAsync(ProgramDTO input)
        {
            return Record(nameof(AddProgramAsync), input);
        }

        /// <summary>Records UpdateProgramAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateProgramAsync(ProgramUpdateDTO input)
        {
            return Record(nameof(UpdateProgramAsync), input);
        }

        /// <summary>Records DeleteProgramAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteProgramAsync(int id)
        {
            return Record(nameof(DeleteProgramAsync), id);
        }
    }
}
