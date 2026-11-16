namespace CatholicConnect.Parish.Infrastructure.Interfaces.Confirmation
{
    /// <summary>
    /// Data access of the confirmation register of the signed-in user's parish (Parish.usp_Confirmation_Manage); the parish and the caller come from UserContextData.
    /// </summary>
    public interface IConfirmationRepository
    {
        /// <summary>
        /// Reads one page of the confirmation register.
        /// </summary>
        /// <param name="query">The paging, search, sort and date range.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<ConfirmationListResult>> GetConfirmationListAsync(SacramentQueryDTO query);

        /// <summary>
        /// Reads one confirmation entry.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The entry, or null when it is not of the parish (or not of the caller's family for role 10).</returns>
        Task<ConfirmationResult?> GetConfirmationByIdAsync(int id);

        /// <summary>
        /// Reads the defaults of the confirmation form.
        /// </summary>
        /// <returns>The code setting, the prefix, the parish name and the pastor name.</returns>
        Task<SacramentOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Reads the data of a confirmation certificate.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The entry and the parish header, or null when the entry is not readable.</returns>
        Task<SacramentCertificateResult<ConfirmationResult>?> GetCertificateAsync(int id);

        /// <summary>
        /// Adds a confirmation entry.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<SacramentSaveResult> AddConfirmationAsync(ConfirmationDTO input);

        /// <summary>
        /// Updates a confirmation entry.
        /// </summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome of the update.</returns>
        Task<SacramentSaveResult> UpdateConfirmationAsync(ConfirmationUpdateDTO input);

        /// <summary>
        /// Deletes (soft delete) a confirmation entry.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<SacramentSaveResult> DeleteConfirmationAsync(int id);
    }
}
