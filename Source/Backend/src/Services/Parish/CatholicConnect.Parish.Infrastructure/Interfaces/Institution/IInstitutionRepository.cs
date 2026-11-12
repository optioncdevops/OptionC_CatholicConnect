namespace CatholicConnect.Parish.Infrastructure.Interfaces.Institution
{
    /// <summary>
    /// Data access of the institutions of the signed-in user's parish (Parish.usp_Institution_Manage).
    /// </summary>
    public interface IInstitutionRepository
    {
        /// <summary>
        /// Reads one page of the institutions of the parish.
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<InstitutionListResult>> GetInstitutionListAsync(InstitutionQueryDTO query);

        /// <summary>
        /// Reads one institution of the parish.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The institution, or null.</returns>
        Task<InstitutionResult?> GetInstitutionByIdAsync(int id);

        /// <summary>
        /// Reads the lists of the institution form and of the office bearer dialog.
        /// </summary>
        /// <returns>The lists.</returns>
        Task<InstitutionOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Adds an institution to the parish.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        Task<InstitutionSaveResult> AddInstitutionAsync(InstitutionDTO input);

        /// <summary>
        /// Updates an institution of the parish.
        /// </summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        Task<InstitutionSaveResult> UpdateInstitutionAsync(InstitutionUpdateDTO input);

        /// <summary>
        /// Deletes an institution of the parish with its office bearers.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome.</returns>
        Task<InstitutionSaveResult> DeleteInstitutionAsync(int id);
    }
}
