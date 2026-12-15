namespace CatholicConnect.Seminary.Application.Contracts.Application
{
    /// <summary>
    /// Business logic of Admissions (feature 2; URD 7.3, 8.3, 9.2, 10.1): the applications of the entered seminary, their checklist and papers, the duplicate check, Accept and Return.
    /// </summary>
    public interface IApplicationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the applications of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Admissions list.
        /// Request Flow: ApplicationController.GetApplications() -> IApplicationService.GetListAsync() -> IApplicationRepository.GetListAsync().
        /// Validation Details: ApplicationQueryDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IApplicationRepository.GetListAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The paging, search, sort and status filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetListAsync(ApplicationQueryDTO query);

        /// <summary>
        /// Returns the number of applications of the entered seminary, in all and by status.
        /// </summary>
        /// <remarks>
        /// Purpose: The counts beside the tabs of the Admissions list.
        /// Request Flow: ApplicationController.GetApplicationCounts() -> IApplicationService.GetCountsAsync() -> IApplicationRepository.GetCountsAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: None beyond the seminary scope.
        /// Repository Interaction: Calls IApplicationRepository.GetCountsAsync().
        /// Response Details: Success with an ApplicationCountsResult; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the counts.</returns>
        Task<ResultArgs> GetCountsAsync();

        /// <summary>
        /// Returns one application with its checklist and activity.
        /// </summary>
        /// <remarks>
        /// Purpose: The application page.
        /// Request Flow: ApplicationController.GetApplication() -> IApplicationService.GetByIdAsync() -> IApplicationRepository.GetByIdAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Another seminary's application answers NotFound.
        /// Repository Interaction: Calls IApplicationRepository.GetByIdAsync().
        /// Response Details: Success with an ApplicationDetailResult; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="id">The application.</param>
        /// <returns>ResultArgs containing the application.</returns>
        Task<ResultArgs> GetByIdAsync(int id);

        /// <summary>
        /// Returns the lists of the Admissions forms.
        /// </summary>
        /// <remarks>
        /// Purpose: The sponsor, Formator and year level choices.
        /// Request Flow: ApplicationController.GetApplicationLookups() -> IApplicationService.GetLookupsAsync() -> IApplicationRepository.GetLookupsAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Read only.
        /// Repository Interaction: Calls IApplicationRepository.GetLookupsAsync().
        /// Response Details: Success with an ApplicationLookupsResult; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetLookupsAsync();

        /// <summary>
        /// Returns the seminarians and applications of any seminary that may be the same person.
        /// </summary>
        /// <remarks>
        /// Purpose: The duplicate check of the Add Paper Application form.
        /// Request Flow: ApplicationController.GetApplicationDuplicates() -> IApplicationService.GetDuplicatesAsync() -> IApplicationRepository.GetDuplicatesAsync().
        /// Validation Details: DuplicateQueryDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A warning only; the Admin decides.
        /// Repository Interaction: Calls IApplicationRepository.GetDuplicatesAsync().
        /// Response Details: Success with the rows; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The name, date of birth and e-mail.</param>
        /// <returns>ResultArgs containing the rows.</returns>
        Task<ResultArgs> GetDuplicatesAsync(DuplicateQueryDTO query);

        /// <summary>
        /// Returns the file of one document of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: A paper download.
        /// Request Flow: ApplicationController.GetApplicationDocument() -> IApplicationService.GetDocumentAsync() -> IApplicationRepository.GetDocumentAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: A confidential document needs the Confidential Documents right (checked and audited in SQL Server); the stored name comes from the row, never from the request.
        /// Repository Interaction: Calls IApplicationRepository.GetDocumentAsync().
        /// Response Details: Success with a FileDownloadResult; Forbidden; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="documentId">The document.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetDocumentAsync(int documentId);

        /// <summary>
        /// Returns a signed, short-lived link to one document of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Open a paper by URL in the browser.
        /// Request Flow: ApplicationController.GetApplicationDocumentLink() -> IApplicationService.GetDocumentLinkAsync() -> IApplicationRepository.GetDocumentAsync() and IFileLinkService.CreateLink().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: The same access check and audit row as a download (Confidential Documents right, in SQL Server); the link is made only when it allows the read.
        /// Repository Interaction: Calls IApplicationRepository.GetDocumentAsync().
        /// Response Details: Success with a DocumentLinkResult; Forbidden; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="documentId">The document.</param>
        /// <returns>ResultArgs containing the link.</returns>
        Task<ResultArgs> GetDocumentLinkAsync(int documentId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a paper application.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Paper Application.
        /// Request Flow: ApplicationController.SaveApplication() -> IApplicationService.AddAsync() -> IApplicationRepository.AddAsync().
        /// Validation Details: ApplicationDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: The number and the checklist are made in SQL Server.
        /// Repository Interaction: Calls IApplicationRepository.AddAsync().
        /// Response Details: Created with the new id; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The application.</param>
        /// <returns>ResultArgs containing the new id.</returns>
        Task<ResultArgs> AddAsync(ApplicationDTO input);

        /// <summary>
        /// Stores a paper for one checklist row.
        /// </summary>
        /// <remarks>
        /// Purpose: Attach a paper.
        /// Request Flow: ApplicationController.SaveApplicationDocument() -> IApplicationService.AttachDocumentAsync() -> IFileHandlerService.SaveFileAsAsync() and IApplicationRepository.AttachDocumentAsync().
        /// Validation Details: ApplicationDocumentDTOValidator ran before the action; the file type is found from its first bytes.
        /// Business Logic: The stored name is generated; the file is removed again when the row refuses it.
        /// Repository Interaction: Calls IApplicationRepository.AttachDocumentAsync().
        /// Response Details: Created with the document id; BadRequest; UnsupportedMediaType; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The checklist row and the file.</param>
        /// <returns>ResultArgs containing the document id.</returns>
        Task<ResultArgs> AttachDocumentAsync(ApplicationDocumentDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the details of an open application of the caller's seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Application.
        /// Request Flow: ApplicationController.UpdateApplication() -> IApplicationService.UpdateAsync() -> IApplicationRepository.UpdateAsync().
        /// Validation Details: ApplicationUpdateDTOValidator ran before the action.
        /// Business Logic: Only New, Missing Items or Ready applications change; the checklist, status and number stay.
        /// Repository Interaction: IApplicationRepository.UpdateAsync().
        /// Response Details: Success "Updated Successfully."; NotFound; UnprocessableEntity (closed, or the state is not of the country); UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The application and its new details.</param>
        /// <returns>ResultArgs containing the application id.</returns>
        Task<ResultArgs> UpdateAsync(ApplicationUpdateDTO input);

        /// <summary>
        /// Sets the status, note and expiry of one checklist row.
        /// </summary>
        /// <remarks>
        /// Purpose: The checklist.
        /// Request Flow: ApplicationController.UpdateChecklistItem() -> IApplicationService.UpdateItemAsync() -> IApplicationRepository.UpdateItemAsync().
        /// Validation Details: ChecklistItemDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: The application status follows the required rows.
        /// Repository Interaction: Calls IApplicationRepository.UpdateItemAsync().
        /// Response Details: Success with the new application status; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The row and its values.</param>
        /// <returns>ResultArgs containing the new application status.</returns>
        Task<ResultArgs> UpdateItemAsync(ChecklistItemDTO input);

        /// <summary>
        /// Accepts a Ready application.
        /// </summary>
        /// <remarks>
        /// Purpose: Accept (Formation Decisions group).
        /// Request Flow: ApplicationController.AcceptApplication() -> IApplicationService.AcceptAsync() -> IApplicationRepository.AcceptAsync().
        /// Validation Details: AcceptApplicationDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: The seminarian record is created in SQL Server.
        /// Repository Interaction: Calls IApplicationRepository.AcceptAsync().
        /// Response Details: Success with the new seminarian id; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The application and the start.</param>
        /// <returns>ResultArgs containing the new seminarian id.</returns>
        Task<ResultArgs> AcceptAsync(AcceptApplicationDTO input);

        /// <summary>
        /// Returns an open application to the sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: Return (Formation Decisions group).
        /// Request Flow: ApplicationController.ReturnApplication() -> IApplicationService.ReturnAsync() -> IApplicationRepository.ReturnAsync().
        /// Validation Details: ReturnApplicationDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: The reason is kept and audited.
        /// Repository Interaction: Calls IApplicationRepository.ReturnAsync().
        /// Response Details: Success; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The application and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ReturnAsync(ReturnApplicationDTO input);

        #endregion PUT Methods
    }
}
