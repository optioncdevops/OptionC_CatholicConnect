namespace CatholicConnect.DPCommon.Infrastructure.Interfaces.Institution
{
    /// <summary>
    /// Data access of the institution register of the Diocese portal (dbo.usp_Institution_Manage, phase IN0). Every call is limited to the signed-in user's diocese; an
    /// institution of another diocese is not found, and one the diocese does not own (kinds 2 and 3) is refused on every write (-3).
    /// </summary>
    public interface IInstitutionRepository
    {
        /// <summary>
        /// Reads one page of the institutions of the diocese.
        /// </summary>
        /// <param name="query">The paging, search, sort, owner kind, type and status filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<InstitutionListResult>> GetListAsync(InstitutionQueryDTO query);

        /// <summary>
        /// Reads one institution.
        /// </summary>
        /// <param name="id">The institution identifier.</param>
        /// <returns>The institution, or null.</returns>
        Task<InstitutionDetailResult?> GetByIdAsync(int id);

        /// <summary>
        /// Reads the lists of the institution forms.
        /// </summary>
        /// <returns>The types, parishes, job role categories and document types.</returns>
        Task<InstitutionOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Reads the live institutions of the diocese whose name is the same as or similar to a name.
        /// </summary>
        /// <param name="query">The name and the institution being edited.</param>
        /// <returns>At most ten institutions.</returns>
        Task<List<InstitutionSimilarResult>> GetSimilarAsync(InstitutionSimilarQueryDTO query);

        /// <summary>
        /// Reads the current Admins of an institution.
        /// </summary>
        /// <param name="id">The institution identifier.</param>
        /// <returns>The Admins (empty when the institution is not found).</returns>
        Task<List<InstitutionAdministratorResult>> GetAdministratorsAsync(int id);

        /// <summary>
        /// Adds an institution with its starter job roles and its first Admin.
        /// </summary>
        /// <param name="input">The owner fields and the first Admin.</param>
        /// <returns>The new identifier, or an InstitutionOutcome refusal.</returns>
        Task<int> AddAsync(InstitutionDTO input);

        /// <summary>
        /// Updates the owner fields of an institution.
        /// </summary>
        /// <param name="input">The institution and its owner fields.</param>
        /// <returns>1 updated, or an InstitutionOutcome refusal.</returns>
        Task<int> UpdateAsync(InstitutionUpdateDTO input);

        /// <summary>
        /// Closes an institution.
        /// </summary>
        /// <param name="input">The institution, the date and the reason.</param>
        /// <returns>1 closed, or an InstitutionOutcome refusal.</returns>
        Task<int> CloseAsync(InstitutionCloseDTO input);

        /// <summary>
        /// Reopens a closed institution.
        /// </summary>
        /// <param name="id">The institution identifier.</param>
        /// <returns>1 reopened, or an InstitutionOutcome refusal.</returns>
        Task<int> ReopenAsync(int id);

        /// <summary>
        /// Deletes (soft delete) an institution.
        /// </summary>
        /// <param name="id">The institution identifier.</param>
        /// <returns>1 deleted, or an InstitutionOutcome refusal.</returns>
        Task<int> DeleteAsync(int id);
    }

    /// <summary>
    /// Data access of the supporting parishes of an institution (dbo.usp_InstitutionParish_Manage). Limited to the signed-in user's diocese and to the institutions it owns.
    /// </summary>
    public interface IInstitutionParishRepository
    {
        /// <summary>
        /// Reads the supporting parishes of an institution, current ones first.
        /// </summary>
        /// <param name="institutionId">The institution identifier.</param>
        /// <returns>The links (empty when the institution is not found).</returns>
        Task<List<InstitutionParishResult>> GetListAsync(int institutionId);

        /// <summary>
        /// Adds a supporting parish.
        /// </summary>
        /// <param name="input">The institution, the parish, the start date and the notes.</param>
        /// <returns>The new identifier, or an InstitutionParishOutcome refusal.</returns>
        Task<int> AddAsync(InstitutionParishDTO input);

        /// <summary>
        /// Ends the support of a parish.
        /// </summary>
        /// <param name="input">The link and the end date.</param>
        /// <returns>1 ended, or an InstitutionParishOutcome refusal.</returns>
        Task<int> EndAsync(InstitutionParishEndDTO input);

        /// <summary>
        /// Deletes (soft delete) a supporting parish entered by mistake.
        /// </summary>
        /// <param name="id">The link identifier.</param>
        /// <returns>1 deleted, or an InstitutionParishOutcome refusal.</returns>
        Task<int> DeleteAsync(int id);
    }

    /// <summary>
    /// Data access of the Institutions import (dbo.usp_InstitutionImport_Manage). The rows travel as one JSON array; nothing is staged.
    /// </summary>
    public interface IInstitutionImportRepository
    {
        /// <summary>
        /// Checks the rows against the database without saving anything.
        /// </summary>
        /// <param name="rows">The rows that passed the shape checks.</param>
        /// <returns>Every finding (errors and warnings).</returns>
        Task<List<InstitutionImportFindingResult>> CheckRowsAsync(IReadOnlyList<InstitutionImportRowDTO> rows);

        /// <summary>
        /// Re-checks the rows and saves every row without an error, in one transaction.
        /// </summary>
        /// <param name="rows">The rows that passed the shape checks.</param>
        /// <returns>The error findings of the rows not saved and the number saved.</returns>
        Task<InstitutionImportOutcomeResult> CommitRowsAsync(IReadOnlyList<InstitutionImportRowDTO> rows);
    }
}
