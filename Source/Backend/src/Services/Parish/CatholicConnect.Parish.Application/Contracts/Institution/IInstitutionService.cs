namespace CatholicConnect.Parish.Application.Contracts.Institution
{
    /// <summary>
    /// Business operations of the Institutions screens of the signed-in user's parish.
    /// </summary>
    public interface IInstitutionService
    {
        /// <summary>
        /// Returns one page of the institutions of the parish.
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetInstitutionListAsync(InstitutionQueryDTO query);

        /// <summary>
        /// Returns one institution of the parish.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing the institution.</returns>
        Task<ResultArgs> GetInstitutionByIdAsync(int id);

        /// <summary>
        /// Returns the lists of the institution form and of the office bearer dialog.
        /// </summary>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetOptionsAsync();

        /// <summary>
        /// Adds an institution to the parish.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddInstitutionAsync(InstitutionDTO input);

        /// <summary>
        /// Updates an institution of the parish.
        /// </summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateInstitutionAsync(InstitutionUpdateDTO input);

        /// <summary>
        /// Deletes an institution of the parish with its office bearers.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteInstitutionAsync(int id);
    }
}
