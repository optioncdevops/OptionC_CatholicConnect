namespace CatholicConnect.Seminary.Infrastructure.Interfaces.Application
{
    /// <summary>
    /// Data access of Admissions (Seminary.usp_Application_Manage, script 629). The seminary and the caller always come from UserContextData.
    /// </summary>
    public interface IApplicationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the applications of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Admissions list.
        /// Request Flow: ApplicationService.GetListAsync() -> IApplicationRepository.GetListAsync() -> SQL Server.
        /// Validation Details: ApplicationQueryDTOValidator ran before the action.
        /// Business Logic: Filtered by status, paged, searched and sorted in SQL Server.
        /// Repository Interaction: StoredProcedure.ApplicationManage, ActionId DefaultNumber.Three.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search, sort and status filter.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<ApplicationListResult>> GetListAsync(ApplicationQueryDTO query);

        /// <summary>
        /// Reads the number of applications of the entered seminary, in all and by status.
        /// </summary>
        /// <remarks>
        /// Purpose: The counts beside the tabs of the Admissions list.
        /// Request Flow: ApplicationService.GetCountsAsync() -> IApplicationRepository.GetCountsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Counted in SQL Server, deleted applications left out.
        /// Repository Interaction: StoredProcedure.ApplicationCounts (one action, no ActionId).
        /// Response Details: One row of counts; zeros when the seminary has no application.
        /// </remarks>
        /// <returns>The counts.</returns>
        Task<ApplicationCountsResult> GetCountsAsync();

        /// <summary>
        /// Reads one application of the entered seminary with its checklist and activity.
        /// </summary>
        /// <remarks>
        /// Purpose: The application page.
        /// Request Flow: ApplicationService.GetByIdAsync() -> IApplicationRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Seminary scope in SQL Server; the education JSON is read into rows.
        /// Repository Interaction: StoredProcedure.ApplicationManage, ActionId DefaultNumber.Two.
        /// Response Details: The application, or null.
        /// </remarks>
        /// <param name="id">The application.</param>
        /// <returns>The application, or null.</returns>
        Task<ApplicationDetailResult?> GetByIdAsync(int id);

        /// <summary>
        /// Reads the lists of the Admissions forms.
        /// </summary>
        /// <remarks>
        /// Purpose: The sponsor, Formator and year level choices.
        /// Request Flow: ApplicationService.GetLookupsAsync() -> IApplicationRepository.GetLookupsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Read only.
        /// Repository Interaction: StoredProcedure.ApplicationManage, ActionId DefaultNumber.Four.
        /// Response Details: The lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        Task<ApplicationLookupsResult> GetLookupsAsync();

        /// <summary>
        /// Reads the seminarians and applications of any seminary that may be the same person.
        /// </summary>
        /// <remarks>
        /// Purpose: The duplicate check of the Add Paper Application form.
        /// Request Flow: ApplicationService.GetDuplicatesAsync() -> IApplicationRepository.GetDuplicatesAsync() -> SQL Server.
        /// Validation Details: DuplicateQueryDTOValidator ran before the action.
        /// Business Logic: Same name and date of birth, or same e-mail.
        /// Repository Interaction: StoredProcedure.ApplicationManage, ActionId DefaultNumber.Five.
        /// Response Details: The rows.
        /// </remarks>
        /// <param name="query">The name, date of birth and e-mail.</param>
        /// <returns>The rows.</returns>
        Task<List<DuplicateResult>> GetDuplicatesAsync(DuplicateQueryDTO query);

        /// <summary>
        /// Reads the stored file of a document of the entered seminary, after the access check.
        /// </summary>
        /// <remarks>
        /// Purpose: A paper download.
        /// Request Flow: ApplicationService.GetDocumentAsync() -> IApplicationRepository.GetDocumentAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: In SQL Server: a confidential document needs the Confidential Documents right; a view or a refusal is audited.
        /// Repository Interaction: StoredProcedure.ApplicationManage, ActionId DefaultNumber.Eight.
        /// Response Details: The file names and the outcome.
        /// </remarks>
        /// <param name="documentId">The document.</param>
        /// <returns>The file names and the outcome.</returns>
        Task<DocumentFileResult> GetDocumentAsync(int documentId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a paper application with its checklist.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Paper Application.
        /// Request Flow: ApplicationService.AddAsync() -> IApplicationRepository.AddAsync() -> SQL Server.
        /// Validation Details: ApplicationDTOValidator ran before the action.
        /// Business Logic: In SQL Server: the number, the checklist rows and the audit row; the guardian only under 18.
        /// Repository Interaction: StoredProcedure.ApplicationManage, ActionId DefaultNumber.One.
        /// Response Details: The new id.
        /// </remarks>
        /// <param name="input">The application.</param>
        /// <returns>The new id.</returns>
        Task<int> AddAsync(ApplicationDTO input);

        /// <summary>
        /// Records a stored paper for one checklist row.
        /// </summary>
        /// <remarks>
        /// Purpose: Attach a paper.
        /// Request Flow: ApplicationService.AttachDocumentAsync() -> IApplicationRepository.AttachDocumentAsync() -> SQL Server.
        /// Validation Details: ApplicationDocumentDTOValidator ran before the action; the file was saved and its type found from its first bytes.
        /// Business Logic: In SQL Server: a new document version, the row Received, the application status recomputed.
        /// Repository Interaction: StoredProcedure.ApplicationManage, ActionId DefaultNumber.Seven.
        /// Response Details: The new document id, or a negative result code.
        /// </remarks>
        /// <param name="record">The row and the stored file.</param>
        /// <returns>The new document id, or a negative result code.</returns>
        Task<int> AttachDocumentAsync(ApplicationDocumentRecordDTO record);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the details of an open application of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Application.
        /// Request Flow: ApplicationService.UpdateAsync() -> IApplicationRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: ApplicationUpdateDTOValidator ran before the action.
        /// Business Logic: In SQL Server: every field of the add form is replaced; the checklist, status and number stay; an Edit audit row.
        /// Repository Interaction: StoredProcedure.ApplicationManage, ActionId DefaultNumber.Eleven.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The application and its new details.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> UpdateAsync(ApplicationUpdateDTO input);

        /// <summary>
        /// Sets the status, note and expiry of one checklist row.
        /// </summary>
        /// <remarks>
        /// Purpose: The checklist.
        /// Request Flow: ApplicationService.UpdateItemAsync() -> IApplicationRepository.UpdateItemAsync() -> SQL Server.
        /// Validation Details: ChecklistItemDTOValidator ran before the action.
        /// Business Logic: In SQL Server: the application status is recomputed.
        /// Repository Interaction: StoredProcedure.ApplicationManage, ActionId DefaultNumber.Six.
        /// Response Details: The new application status, or a negative result code.
        /// </remarks>
        /// <param name="input">The row and its values.</param>
        /// <returns>The new application status, or a negative result code.</returns>
        Task<int> UpdateItemAsync(ChecklistItemDTO input);

        /// <summary>
        /// Accepts a Ready application: the seminarian record is created.
        /// </summary>
        /// <remarks>
        /// Purpose: Accept.
        /// Request Flow: ApplicationService.AcceptAsync() -> IApplicationRepository.AcceptAsync() -> SQL Server.
        /// Validation Details: AcceptApplicationDTOValidator ran before the action; the Formation Decisions group was checked.
        /// Business Logic: In SQL Server, in one transaction.
        /// Repository Interaction: StoredProcedure.ApplicationManage, ActionId DefaultNumber.Nine.
        /// Response Details: The new seminarian id, or a negative result code.
        /// </remarks>
        /// <param name="input">The application and the start.</param>
        /// <returns>The new seminarian id, or a negative result code.</returns>
        Task<int> AcceptAsync(AcceptApplicationDTO input);

        /// <summary>
        /// Returns an open application to the sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: Return.
        /// Request Flow: ApplicationService.ReturnAsync() -> IApplicationRepository.ReturnAsync() -> SQL Server.
        /// Validation Details: ReturnApplicationDTOValidator ran before the action; the Formation Decisions group was checked.
        /// Business Logic: In SQL Server: status 5 with the reason, audited.
        /// Repository Interaction: StoredProcedure.ApplicationManage, ActionId DefaultNumber.Ten.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The application and the reason.</param>
        /// <returns>1 or a negative result code.</returns>
        Task<int> ReturnAsync(ReturnApplicationDTO input);

        #endregion PUT Methods
    }
}
