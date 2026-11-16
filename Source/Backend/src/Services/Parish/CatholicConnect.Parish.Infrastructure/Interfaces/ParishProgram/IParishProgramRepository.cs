namespace CatholicConnect.Parish.Infrastructure.Interfaces.ParishProgram
{
    /// <summary>
    /// Data access of the programs (Parish.usp_ParishProgram_Manage) for the signed-in user's parish.
    /// </summary>
    public interface IParishProgramRepository
    {
        /// <summary>Reads one page of the programs.</summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<ParishProgramListResult>> GetListAsync(ParishProgramQueryDTO query);

        /// <summary>Reads one program.</summary>
        /// <param name="id">The program identifier.</param>
        /// <returns>The program, or null.</returns>
        Task<ParishProgramResult?> GetByIdAsync(int id);

        /// <summary>Adds a program.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        Task<ParishProgramSaveResult> AddAsync(ParishProgramDTO input);

        /// <summary>Updates a program.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        Task<ParishProgramSaveResult> UpdateAsync(ParishProgramUpdateDTO input);

        /// <summary>Deletes (soft delete) a program.</summary>
        /// <param name="id">The program identifier.</param>
        /// <returns>The outcome.</returns>
        Task<ParishProgramSaveResult> DeleteAsync(int id);
    }
}
