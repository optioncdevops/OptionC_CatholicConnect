namespace CatholicConnect.Donor.Application.Contracts.Organization
{
    /// <summary>
    /// Service contract of the organisations of the SuperAdmin (legacy add-organization, ecosystem-accessrights).
    /// Acts as the business-logic layer between OrganizationController and IOrganizationRepository.
    /// </summary>
    public interface IOrganizationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the organisation list.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation list of the SuperAdmin.
        /// Request Flow: OrganizationController.GetList() -> IOrganizationService.GetListAsync() -> IOrganizationRepository.GetListAsync().
        /// Validation Details: OrganizationQueryDTOValidator ran before the action.
        /// Business Logic: None beyond the procedure.
        /// Repository Interaction: Calls IOrganizationRepository.GetListAsync().
        /// Response Details: ResultArgs with a PagedResult, or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetListAsync(OrganizationQueryDTO query);

        /// <summary>
        /// Returns every field of one organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation form in edit mode.
        /// Request Flow: OrganizationController.GetById() -> IOrganizationService.GetByIdAsync() -> IOrganizationRepository.GetByIdAsync().
        /// Validation Details: None.
        /// Business Logic: An unknown organisation is NotFound.
        /// Repository Interaction: Calls IOrganizationRepository.GetByIdAsync().
        /// Response Details: ResultArgs with the organisation, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>ResultArgs with the organisation.</returns>
        Task<ResultArgs> GetByIdAsync(int organizationId);

        /// <summary>
        /// Returns the logo of an organisation as a file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo; the browser never receives a path.
        /// Request Flow: OrganizationController.GetLogo() -> IOrganizationService.GetLogoAsync() -> IOrganizationRepository.GetLogoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: None.
        /// Business Logic: An unknown organisation, no logo or a missing file is NotFound.
        /// Repository Interaction: Calls IOrganizationRepository.GetLogoFileNameAsync().
        /// Response Details: ResultArgs with a FileDownloadResult, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>ResultArgs with the file.</returns>
        Task<ResultArgs> GetLogoAsync(int organizationId);

        /// <summary>
        /// Returns one page of the organisation access rights.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation access rights page.
        /// Request Flow: OrganizationController.GetAccessRights() -> IOrganizationService.GetAccessRightsAsync() -> IOrganizationRepository.GetAccessRightsAsync().
        /// Validation Details: OrganizationQueryDTOValidator ran before the action.
        /// Business Logic: Only organisations whose licence has not ended.
        /// Repository Interaction: Calls IOrganizationRepository.GetAccessRightsAsync().
        /// Response Details: ResultArgs with a PagedResult, or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetAccessRightsAsync(OrganizationQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates an organisation and its first Admin.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Organization.
        /// Request Flow: OrganizationController.Create() -> IOrganizationService.CreateAsync() -> IOrganizationRepository.CreateAsync().
        /// Validation Details: OrganizationCreateDTOValidator ran before the action.
        /// Business Logic: The outcome of the procedure decides the answer.
        /// Repository Interaction: Calls IOrganizationRepository.CreateAsync().
        /// Response Details: ResultArgs with Created, Conflict, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> CreateAsync(OrganizationCreateDTO input);

        /// <summary>
        /// Stores the logo of an organisation, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo upload of the organisation form.
        /// Request Flow: OrganizationController.UploadLogo() -> IOrganizationService.UploadLogoAsync() -> IFileHandlerService.SaveFileAsAsync() and IOrganizationRepository.SetLogoAsync().
        /// Validation Details: OrganizationLogoDTOValidator ran before the action.
        /// Business Logic: Server-generated file name; the old file is deleted only after the new one is recorded.
        /// Repository Interaction: Calls IOrganizationRepository.SetLogoAsync().
        /// Response Details: ResultArgs with Success, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="input">The organisation and the image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UploadLogoAsync(OrganizationLogoDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Organization.
        /// Request Flow: OrganizationController.Update() -> IOrganizationService.UpdateAsync() -> IOrganizationRepository.UpdateAsync().
        /// Validation Details: OrganizationUpdateDTOValidator ran before the action.
        /// Business Logic: The outcome of the procedure decides the answer.
        /// Repository Interaction: Calls IOrganizationRepository.UpdateAsync().
        /// Response Details: ResultArgs with Success, NotFound, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(OrganizationUpdateDTO input);

        /// <summary>
        /// Saves the organisation access rights of one page.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the organisation access rights.
        /// Request Flow: OrganizationController.SaveAccessRights() -> IOrganizationService.SaveAccessRightsAsync() -> IOrganizationRepository.SaveAccessRightsAsync().
        /// Validation Details: OrganizationAccessDTOValidator ran before the action.
        /// Business Logic: None beyond the procedure.
        /// Repository Interaction: Calls IOrganizationRepository.SaveAccessRightsAsync().
        /// Response Details: ResultArgs with Success or InternalServerError.
        /// </remarks>
        /// <param name="input">The rows.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveAccessRightsAsync(OrganizationAccessDTO input);

        #endregion PUT Methods
    }
}
