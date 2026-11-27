namespace CatholicConnect.ParishAcutis.Application.Contracts.Organization
{
    /// <summary>
    /// Service contract of the Donor and Event organisations kept by the Acutis portal (moved from the Donor SuperAdmin, owner decisions 2026-11-26; data in optionccom_ed).
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the Organizations and Organization Access Rights screens, maps the procedure outcomes to the catalog messages and logs failures.
    /// </summary>
    public interface IOrganizationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: The Organizations list (server-side paging, search and sort).
        /// Request Flow: OrganizationController.GetOrganizations() -> IOrganizationService.GetOrganizationListAsync() -> IOrganizationRepository.GetOrganizationListAsync().
        /// Validation Details: OrganizationQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given (the validator owns the limits).
        /// Repository Interaction: Calls IOrganizationRepository.GetOrganizationListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetOrganizationListAsync(OrganizationQueryDTO query);

        /// <summary>
        /// Returns one organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the organisation form.
        /// Request Flow: OrganizationController.GetOrganization() -> IOrganizationService.GetOrganizationByIdAsync() -> IOrganizationRepository.GetOrganizationByIdAsync().
        /// Validation Details: The request must carry a user; the id must be positive.
        /// Business Logic: An unknown organisation answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IOrganizationRepository.GetOrganizationByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; BadRequest; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="organizationId">The organisation identifier.</param>
        /// <returns>ResultArgs containing the organisation.</returns>
        Task<ResultArgs> GetOrganizationByIdAsync(int organizationId);

        /// <summary>
        /// Returns the states and countries of the organisation form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the State and Country selects with the lists of optionccom_ed.
        /// Request Flow: OrganizationController.GetOrganizationOptions() -> IOrganizationService.GetOrganizationOptionsAsync() -> IOrganizationRepository.GetOrganizationOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None beyond the read.
        /// Repository Interaction: Calls IOrganizationRepository.GetOrganizationOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the two lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetOrganizationOptionsAsync();

        /// <summary>
        /// Returns one page of the organisations whose Donor licence has not ended, with their access.
        /// </summary>
        /// <remarks>
        /// Purpose: The Organization Access Rights list (server-side paging, search and sort).
        /// Request Flow: OrganizationAccessRightController.GetOrganizationAccessRights() -> IOrganizationService.GetAccessRightListAsync() -> IOrganizationRepository.GetAccessRightListAsync().
        /// Validation Details: OrganizationQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IOrganizationRepository.GetAccessRightListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetAccessRightListAsync(OrganizationQueryDTO query);

        /// <summary>
        /// Returns an organisation's logo for the organisation form (signed-in user).
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on the organisation form.
        /// Request Flow: OrganizationController.GetOrganizationLogo() -> IOrganizationService.GetOrganizationLogoAsync() -> IOrganizationService.GetPublicOrganizationLogoAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The same file as the public read, behind the Organizations right.
        /// Repository Interaction: Through GetPublicOrganizationLogoAsync.
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; BadRequest; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="organizationId">The organisation identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetOrganizationLogoAsync(int organizationId);

        /// <summary>
        /// Returns an organisation's logo without a signed-in user, for Donor's server.
        /// </summary>
        /// <remarks>
        /// Purpose: Donor shows the logos uploaded in the Acutis portal on its Subscribe page; its server fetches them here.
        /// Request Flow: OrganizationLogoController.GetOrganizationLogoImage() -> IOrganizationService.GetPublicOrganizationLogoAsync() -> IOrganizationRepository.GetLogoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The id must be positive.
        /// Business Logic: Only the image is returned (PNG or JPEG by the stored name), never a path or a file name; a missing file is logged and answers NotFound.
        /// Repository Interaction: Calls IOrganizationRepository.GetLogoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult; BadRequest; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="organizationId">The organisation identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetPublicOrganizationLogoAsync(int organizationId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an organisation with its first Admin account.
        /// </summary>
        /// <remarks>
        /// Purpose: The add of the organisation form.
        /// Request Flow: OrganizationController.SaveOrganization() -> IOrganizationService.AddOrganizationAsync() -> IOrganizationRepository.AddOrganizationAsync().
        /// Validation Details: OrganizationCreateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Outcome 1 Created "Saved Successfully." with the new id; 3 Conflict (e-mail of another organisation); 12 UnprocessableEntity (state or country).
        /// Repository Interaction: Calls IOrganizationRepository.AddOrganizationAsync().
        /// Response Details: Created; Conflict; UnprocessableEntity; UnAuthorized; InternalServerError (an unknown outcome, or an exception, logged).
        /// </remarks>
        /// <param name="input">The organisation, its e-mail and the Admin password.</param>
        /// <returns>ResultArgs containing the outcome and the new id.</returns>
        Task<ResultArgs> AddOrganizationAsync(OrganizationCreateDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit of the organisation form.
        /// Request Flow: OrganizationController.UpdateOrganization() -> IOrganizationService.UpdateOrganizationAsync() -> IOrganizationRepository.UpdateOrganizationAsync().
        /// Validation Details: OrganizationUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Outcome 1 Success "Updated Successfully."; 2 NotFound "No Record Found."; 12 UnprocessableEntity (state or country).
        /// Repository Interaction: Calls IOrganizationRepository.UpdateOrganizationAsync().
        /// Response Details: Success; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (an unknown outcome, or an exception, logged).
        /// </remarks>
        /// <param name="input">The organisation identifier and its columns.</param>
        /// <returns>ResultArgs with the outcome message.</returns>
        Task<ResultArgs> UpdateOrganizationAsync(OrganizationUpdateDTO input);

        /// <summary>
        /// Saves the Donor and Event access of a page of organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: The save of the Organization Access Rights page.
        /// Request Flow: OrganizationAccessRightController.SaveOrganizationAccessRights() -> IOrganizationService.SaveAccessRightsAsync() -> IOrganizationRepository.SaveAccessRightsAsync().
        /// Validation Details: OrganizationAccessDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Only organisations whose licence has not ended change; the answer carries the number changed.
        /// Repository Interaction: Calls IOrganizationRepository.SaveAccessRightsAsync().
        /// Response Details: Success "Updated Successfully." with the outcome; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The rows to save.</param>
        /// <returns>ResultArgs containing the outcome and the rows changed.</returns>
        Task<ResultArgs> SaveAccessRightsAsync(OrganizationAccessDTO input);

        /// <summary>
        /// Stores an organisation's logo.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo upload of the organisation form.
        /// Request Flow: OrganizationController.SaveOrganizationLogo() -> IOrganizationService.SaveOrganizationLogoAsync() -> IFileHandlerService.SaveFileAsAsync() and IOrganizationRepository.SetLogoAsync().
        /// Validation Details: OrganizationLogoDTOValidator ran before the action (PNG or JPEG by content, at most 1 MB); the request must carry a user.
        /// Business Logic: The file is saved under OrganizationFilePaths.LogoFolder with a server-chosen name; the replaced file is removed; on an unknown organisation or a
        /// failure the new file is removed again.
        /// Repository Interaction: Calls IOrganizationRepository.SetLogoAsync().
        /// Response Details: Success "Updated Successfully."; UnAuthorized; BadRequest; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The organisation and the image.</param>
        /// <returns>ResultArgs with the outcome message.</returns>
        Task<ResultArgs> SaveOrganizationLogoAsync(OrganizationLogoDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes an organisation's logo.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove Logo of the organisation form.
        /// Request Flow: OrganizationController.DeleteOrganizationLogo() -> IOrganizationService.DeleteOrganizationLogoAsync() -> IOrganizationRepository.ClearLogoAsync().
        /// Validation Details: The request must carry a user; the id must be positive.
        /// Business Logic: The record is removed, then the file; a failed file removal is logged and the answer stays Deleted.
        /// Repository Interaction: Calls IOrganizationRepository.ClearLogoAsync().
        /// Response Details: Success "Deleted Successfully."; UnAuthorized; BadRequest; NotFound (no logo); InternalServerError (logged).
        /// </remarks>
        /// <param name="organizationId">The organisation identifier.</param>
        /// <returns>ResultArgs with the outcome message.</returns>
        Task<ResultArgs> DeleteOrganizationLogoAsync(int organizationId);

        #endregion DELETE Methods
    }
}
