namespace CatholicConnect.Seminary.Infrastructure.Interfaces.Seminarian
{
    /// <summary>
    /// Data access of Seminarians (Seminary.usp_Seminarian_Manage, script 630). The seminary and the caller always come from UserContextData; who sees whom is decided in SQL Server.
    /// </summary>
    public interface ISeminarianRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the seminarians the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The Seminarians list.
        /// Request Flow: SeminarianService.GetListAsync() -> ISeminarianRepository.GetListAsync() -> SQL Server.
        /// Validation Details: SeminarianQueryDTOValidator ran before the action.
        /// Business Logic: Admin all, Formator his assigned seminarians, Faculty all as a summary; filtered, paged, searched and sorted in SQL Server.
        /// Repository Interaction: StoredProcedure.SeminarianManage, ActionId DefaultNumber.One.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<SeminarianListResult>> GetListAsync(SeminarianQueryDTO query);

        /// <summary>
        /// Reads the profile of one seminarian of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The profile page.
        /// Request Flow: SeminarianService.GetByIdAsync() -> ISeminarianRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Access 0 answers only the access (the refusal is audited in SQL Server); Summary access gets the reduced profile.
        /// Repository Interaction: StoredProcedure.SeminarianManage, ActionId DefaultNumber.Two.
        /// Response Details: The profile, or null when the seminarian is not in the seminary.
        /// </remarks>
        /// <param name="id">The seminarian.</param>
        /// <returns>The profile, or null.</returns>
        Task<SeminarianDetailResult?> GetByIdAsync(int id);

        /// <summary>
        /// Reads the lists of the Seminarians pages.
        /// </summary>
        /// <remarks>
        /// Purpose: The filters and the Change Status form.
        /// Request Flow: SeminarianService.GetLookupsAsync() -> ISeminarianRepository.GetLookupsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Read only.
        /// Repository Interaction: StoredProcedure.SeminarianManage, ActionId DefaultNumber.Three.
        /// Response Details: The lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        Task<SeminarianLookupsResult> GetLookupsAsync();

        /// <summary>
        /// Reads the stored file of a paper of a seminarian, after the access check.
        /// </summary>
        /// <remarks>
        /// Purpose: A paper download from the profile.
        /// Request Flow: SeminarianService.GetDocumentAsync() -> ISeminarianRepository.GetDocumentAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: In SQL Server: Full access and, for a confidential paper, the Confidential Documents right; a view or a refusal is audited.
        /// Repository Interaction: StoredProcedure.SeminarianManage, ActionId DefaultNumber.Five.
        /// Response Details: The file names and the outcome.
        /// </remarks>
        /// <param name="seminarianId">The seminarian.</param>
        /// <param name="documentId">The document.</param>
        /// <returns>The file names and the outcome.</returns>
        Task<DocumentFileResult> GetDocumentAsync(int seminarianId, int documentId);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Records a change of status.
        /// </summary>
        /// <remarks>
        /// Purpose: Change Status.
        /// Request Flow: SeminarianService.ChangeStatusAsync() -> ISeminarianRepository.ChangeStatusAsync() -> SQL Server.
        /// Validation Details: ChangeStatusDTOValidator ran before the action; the Formation Decisions group was checked.
        /// Business Logic: In SQL Server, in one transaction: the allowed change for the current status, the stage, leave and Formator records, the audit row.
        /// Repository Interaction: StoredProcedure.SeminarianManage, ActionId DefaultNumber.Four.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The change.</param>
        /// <returns>1 or a negative result code.</returns>
        Task<int> ChangeStatusAsync(ChangeStatusDTO input);

        #endregion PUT Methods
    }
}
