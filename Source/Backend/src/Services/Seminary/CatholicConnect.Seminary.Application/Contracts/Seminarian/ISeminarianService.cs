namespace CatholicConnect.Seminary.Application.Contracts.Seminarian
{
    /// <summary>
    /// Business logic of Seminarians (feature 3; URD 4.1, 7.4, 8.5, 8.8, 10.1): the list and profile of the seminarians the caller may see, the lists of the pages, Change Status and the
    /// papers of a profile.
    /// </summary>
    public interface ISeminarianService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the seminarians the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The Seminarians list.
        /// Request Flow: SeminarianController.GetSeminarians() -> ISeminarianService.GetListAsync() -> ISeminarianRepository.GetListAsync().
        /// Validation Details: SeminarianQueryDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: Who sees whom is decided in SQL Server.
        /// Repository Interaction: Calls ISeminarianRepository.GetListAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetListAsync(SeminarianQueryDTO query);

        /// <summary>
        /// Returns the profile of one seminarian.
        /// </summary>
        /// <remarks>
        /// Purpose: The profile page.
        /// Request Flow: SeminarianController.GetSeminarian() -> ISeminarianService.GetByIdAsync() -> ISeminarianRepository.GetByIdAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: A seminarian outside the caller's seminarians answers Forbidden (audited in SQL Server).
        /// Repository Interaction: Calls ISeminarianRepository.GetByIdAsync().
        /// Response Details: Success with a SeminarianDetailResult; Forbidden; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="id">The seminarian.</param>
        /// <returns>ResultArgs containing the profile.</returns>
        Task<ResultArgs> GetByIdAsync(int id);

        /// <summary>
        /// Returns the lists of the Seminarians pages.
        /// </summary>
        /// <remarks>
        /// Purpose: The filters and the Change Status form.
        /// Request Flow: SeminarianController.GetSeminarianLookups() -> ISeminarianService.GetLookupsAsync() -> ISeminarianRepository.GetLookupsAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Read only.
        /// Repository Interaction: Calls ISeminarianRepository.GetLookupsAsync().
        /// Response Details: Success with a SeminarianLookupsResult; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetLookupsAsync();

        /// <summary>
        /// Returns the file of one paper of a seminarian.
        /// </summary>
        /// <remarks>
        /// Purpose: A paper download from the profile.
        /// Request Flow: SeminarianController.GetSeminarianDocument() -> ISeminarianService.GetDocumentAsync() -> ISeminarianRepository.GetDocumentAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Full access and, for a confidential paper, the Confidential Documents right (checked and audited in SQL Server).
        /// Repository Interaction: Calls ISeminarianRepository.GetDocumentAsync().
        /// Response Details: Success with a FileDownloadResult; Forbidden; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="seminarianId">The seminarian.</param>
        /// <param name="documentId">The document.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetDocumentAsync(int seminarianId, int documentId);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Records a change of status.
        /// </summary>
        /// <remarks>
        /// Purpose: Change Status (Formation Decisions group).
        /// Request Flow: SeminarianController.ChangeSeminarianStatus() -> ISeminarianService.ChangeStatusAsync() -> ISeminarianRepository.ChangeStatusAsync().
        /// Validation Details: ChangeStatusDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: The allowed changes and their effects are applied in SQL Server.
        /// Repository Interaction: Calls ISeminarianRepository.ChangeStatusAsync().
        /// Response Details: Success; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The change.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ChangeStatusAsync(ChangeStatusDTO input);

        #endregion PUT Methods
    }
}
