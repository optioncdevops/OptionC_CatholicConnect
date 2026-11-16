namespace CatholicConnect.Parish.Application.Contracts.ParishProgram
{
    /// <summary>
    /// Business logic of the programs of the signed-in user's parish.
    /// </summary>
    public interface IParishProgramService
    {
        /// <summary>Returns one page of the programs.</summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetProgramsAsync(ParishProgramQueryDTO query);

        /// <summary>Returns one program.</summary>
        /// <param name="id">The program identifier.</param>
        /// <returns>ResultArgs containing the program.</returns>
        Task<ResultArgs> GetProgramAsync(int id);

        /// <summary>Adds a program.</summary>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddProgramAsync(ParishProgramDTO input);

        /// <summary>Updates a program.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateProgramAsync(ParishProgramUpdateDTO input);

        /// <summary>Deletes a program.</summary>
        /// <param name="id">The program identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteProgramAsync(int id);
    }
}
