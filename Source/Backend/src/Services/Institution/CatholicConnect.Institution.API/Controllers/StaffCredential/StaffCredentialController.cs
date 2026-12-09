namespace CatholicConnect.Institution.API.Controllers.StaffCredential
{
    /// <summary>
    /// API controller of the Licences And Certifications and Catechist Certification tabs of Staff Details in the Institution portal (Institutions phase IN5). Every action
    /// needs an Institution token for an institution and the Licences And Certifications right (feature 12, given by the Admin on the Access tab; GET needs View or Manage,
    /// any other verb needs Manage); the institution comes from the token, never from the request.
    /// Service Responsibility:
    /// - IStaffCredentialService lists, reads, adds, changes and deletes the licences and certifications of a person, serves their copies and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(InstitutionFeature.Credentials)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Institution)]
    [SwaggerTag(InstitutionSwaggerOperationDocs.StaffCredential.ControllerDescription)]
    public class StaffCredentialController(IStaffCredentialService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of a person's licences and certifications.
        /// </summary>
        /// <remarks>
        /// Purpose: The lists of the Licences And Certifications (kinds 1 and 2) and Catechist Certification (kind 3) tabs.
        /// Request Flow: Client API GET -> StaffCredentialController.GetStaffCredentials() -> IStaffCredentialService.GetListAsync() -> Database.
        /// Validation Details: StaffCredentialQueryDTOValidator runs before the action; FeatureAccessFilter checks the right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffCredentialService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of StaffCredentialResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The person's staff row, the kind, paging, search and sort.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Licences And Certifications.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetStaffCredentials)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.StaffCredential.GetStaffCredentialsSummary, Description = InstitutionSwaggerOperationDocs.StaffCredential.GetStaffCredentialsDescription)]
        public async Task<IActionResult> GetStaffCredentials([FromQuery] StaffCredentialQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one licence or certification with its notes.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit dialog.
        /// Request Flow: Client API GET -> StaffCredentialController.GetStaffCredentialById() -> IStaffCredentialService.GetByIdAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffCredentialService.GetByIdAsync().
        /// Response Details: Standard ResultArgs holding a StaffCredentialDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The record identifier.</param>
        /// <returns>The record.</returns>
        /// <response code="200">The record.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Licences And Certifications.</response>
        /// <response code="404">Not a record of the institution.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetStaffCredentialById)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.StaffCredential.GetStaffCredentialByIdSummary, Description = InstitutionSwaggerOperationDocs.StaffCredential.GetStaffCredentialByIdDescription)]
        public async Task<IActionResult> GetStaffCredentialById([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the active credential types of a kind and Other.
        /// </summary>
        /// <remarks>
        /// Purpose: The Type select of the dialogs.
        /// Request Flow: Client API GET -> StaffCredentialController.GetCredentialTypes() -> IStaffCredentialService.GetTypesAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffCredentialService.GetTypesAsync().
        /// Response Details: Standard ResultArgs holding a list of CredentialTypeResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="credentialKind">The kind (1 Licence, 2 Certification, 3 Catechist), or none for every type.</param>
        /// <returns>The types.</returns>
        /// <response code="200">The types.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Licences And Certifications.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetCredentialTypes)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.StaffCredential.GetCredentialTypesSummary, Description = InstitutionSwaggerOperationDocs.StaffCredential.GetCredentialTypesDescription)]
        public async Task<IActionResult> GetCredentialTypes([FromQuery] byte? credentialKind)
        {
            return ApiResultArgs(await service.GetTypesAsync(credentialKind), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the copy of a licence or certification.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download action of the tabs, through an authorized call.
        /// Request Flow: Client API GET -> StaffCredentialController.GetStaffCredentialFile() -> IStaffCredentialService.GetFileAsync() -> Database and file folder.
        /// Validation Details: None; FeatureAccessFilter checks the right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffCredentialService.GetFileAsync().
        /// Response Details: The file with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The record identifier.</param>
        /// <returns>The file.</returns>
        /// <response code="200">The file.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Licences And Certifications.</response>
        /// <response code="404">Not a record of the institution, no copy, or the file is missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetStaffCredentialFile)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.StaffCredential.GetStaffCredentialFileSummary, Description = InstitutionSwaggerOperationDocs.StaffCredential.GetStaffCredentialFileDescription)]
        public async Task<IActionResult> GetStaffCredentialFile([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetFileAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a licence, certification or catechist certification.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of a new record (multipart: the kind, the fields and an optional copy).
        /// Request Flow: Client API POST -> StaffCredentialController.SaveStaffCredential() -> IStaffCredentialService.AddAsync() -> file folder and Database.
        /// Validation Details: StaffCredentialDTOValidator runs before the action; FeatureAccessFilter checks the right (Manage) first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffCredentialService.AddAsync().
        /// Response Details: Standard ResultArgs with status 201 and the new identifier, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The staff row, the kind, the fields and the copy.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form or the copy is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No Manage right on Licences And Certifications.</response>
        /// <response code="404">Not a staff row of the institution.</response>
        /// <response code="422">The type or the dates are not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Institution.SaveStaffCredential)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.StaffCredential.SaveStaffCredentialSummary, Description = InstitutionSwaggerOperationDocs.StaffCredential.SaveStaffCredentialDescription)]
        public async Task<IActionResult> SaveStaffCredential([FromForm] StaffCredentialDTO input)
        {
            return ApiResultArgs(await service.AddAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a licence or certification.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of an existing record (multipart: the fields, an optional new copy, RemoveFile; the kind is kept).
        /// Request Flow: Client API PUT -> StaffCredentialController.UpdateStaffCredential() -> IStaffCredentialService.UpdateAsync() -> file folder and Database.
        /// Validation Details: StaffCredentialUpdateDTOValidator runs before the action; FeatureAccessFilter checks the right (Manage) first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffCredentialService.UpdateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The record, the fields, a new copy or RemoveFile.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form or the copy is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No Manage right on Licences And Certifications.</response>
        /// <response code="404">Not a record of the institution.</response>
        /// <response code="422">The type or the dates are not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Institution.UpdateStaffCredential)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.StaffCredential.UpdateStaffCredentialSummary, Description = InstitutionSwaggerOperationDocs.StaffCredential.UpdateStaffCredentialDescription)]
        public async Task<IActionResult> UpdateStaffCredential([FromForm] StaffCredentialUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a licence or certification and its copy.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the tabs.
        /// Request Flow: Client API DELETE -> StaffCredentialController.DeleteStaffCredential() -> IStaffCredentialService.DeleteAsync() -> Database and file folder.
        /// Validation Details: None; FeatureAccessFilter checks the right (Manage) first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffCredentialService.DeleteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The record identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No Manage right on Licences And Certifications.</response>
        /// <response code="404">Not a record of the institution.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Institution.DeleteStaffCredential)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.StaffCredential.DeleteStaffCredentialSummary, Description = InstitutionSwaggerOperationDocs.StaffCredential.DeleteStaffCredentialDescription)]
        public async Task<IActionResult> DeleteStaffCredential([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
