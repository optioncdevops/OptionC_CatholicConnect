namespace CatholicConnect.ParishAcutis.API.Controllers.Organization
{
    /// <summary>
    /// API controller of the Donor and Event organisations kept by the Acutis portal (menu feature "Organizations"; moved from the Donor SuperAdmin, owner decisions
    /// 2026-11-26): list, details, form options, add with the first Admin account and update. The data lives in optionccom_ed. Every action needs a signed-in user with
    /// the right on the feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IOrganizationService applies the business rules and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishAcutisFeature.Organizations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.ParishAcutis)]
    [SwaggerTag(ParishAcutisSwaggerOperationDocs.Organization.ControllerDescription)]
    public class OrganizationController(IOrganizationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: The Organizations list (server-side paging, search and sort).
        /// Request Flow: Client API GET -> OrganizationController.GetOrganizations() -> IOrganizationService.GetOrganizationListAsync() -> Database (optionccom_ed).
        /// Validation Details: OrganizationQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOrganizationService.GetOrganizationListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of OrganizationListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetOrganizations)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Organization.GetOrganizationsSummary, Description = ParishAcutisSwaggerOperationDocs.Organization.GetOrganizationsDescription)]
        public async Task<IActionResult> GetOrganizations([FromQuery] OrganizationQueryDTO query)
        {
            return ApiResultArgs(await service.GetOrganizationListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the organisation details page.
        /// Request Flow: Client API GET -> OrganizationController.GetOrganization() -> IOrganizationService.GetOrganizationByIdAsync() -> Database (optionccom_ed).
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOrganizationService.GetOrganizationByIdAsync().
        /// Response Details: Standard ResultArgs holding an OrganizationResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="organizationId">The organisation identifier.</param>
        /// <returns>The organisation.</returns>
        /// <response code="200">The organisation.</response>
        /// <response code="400">The id is not positive.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such organisation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetOrganization)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Organization.GetOrganizationSummary, Description = ParishAcutisSwaggerOperationDocs.Organization.GetOrganizationDescription)]
        public async Task<IActionResult> GetOrganization([FromQuery] int organizationId)
        {
            return ApiResultArgs(await service.GetOrganizationByIdAsync(organizationId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the states and countries of the organisation form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the State and Country selects with the lists of optionccom_ed (the values the procedure checks).
        /// Request Flow: Client API GET -> OrganizationController.GetOrganizationOptions() -> IOrganizationService.GetOrganizationOptionsAsync() -> Database (optionccom_ed).
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOrganizationService.GetOrganizationOptionsAsync().
        /// Response Details: Standard ResultArgs holding an OrganizationOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The states and the countries.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetOrganizationOptions)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Organization.GetOrganizationOptionsSummary, Description = ParishAcutisSwaggerOperationDocs.Organization.GetOrganizationOptionsDescription)]
        public async Task<IActionResult> GetOrganizationOptions()
        {
            return ApiResultArgs(await service.GetOrganizationOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns an organisation's logo as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on the organisation form; the browser never receives a file path.
        /// Request Flow: Client API GET -> OrganizationController.GetOrganizationLogo() -> IOrganizationService.GetOrganizationLogoAsync() -> Database (optionccom_ed) and file.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOrganizationService.GetOrganizationLogoAsync().
        /// Response Details: The image file with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="organizationId">The organisation identifier.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such organisation, or it has no logo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetOrganizationLogo)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Organization.GetOrganizationLogoSummary, Description = ParishAcutisSwaggerOperationDocs.Organization.GetOrganizationLogoDescription)]
        public async Task<IActionResult> GetOrganizationLogo([FromQuery] int organizationId)
        {
            return ApiFileResultArgs(await service.GetOrganizationLogoAsync(organizationId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an organisation with its first Admin account.
        /// </summary>
        /// <remarks>
        /// Purpose: The add of the organisation form.
        /// Request Flow: Client API POST -> OrganizationController.SaveOrganization() -> IOrganizationService.AddOrganizationAsync() -> Database (optionccom_ed).
        /// Validation Details: OrganizationCreateDTOValidator runs before the action; FeatureAccessFilter needs Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOrganizationService.AddOrganizationAsync().
        /// Response Details: Standard ResultArgs with status 201 and the new id, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The organisation, its e-mail and the Admin password.</param>
        /// <returns>The outcome and the new id.</returns>
        /// <response code="201">The organisation was added.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">Another organisation already has the e-mail.</response>
        /// <response code="422">The state or the country is not in the lists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.ParishAcutis.SaveOrganization)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Organization.SaveOrganizationSummary, Description = ParishAcutisSwaggerOperationDocs.Organization.SaveOrganizationDescription)]
        public async Task<IActionResult> SaveOrganization([FromBody] OrganizationCreateDTO input)
        {
            return ApiResultArgs(await service.AddOrganizationAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit of the organisation form.
        /// Request Flow: Client API PUT -> OrganizationController.UpdateOrganization() -> IOrganizationService.UpdateOrganizationAsync() -> Database (optionccom_ed).
        /// Validation Details: OrganizationUpdateDTOValidator runs before the action; FeatureAccessFilter needs Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOrganizationService.UpdateOrganizationAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The organisation identifier and its columns.</param>
        /// <returns>The outcome message.</returns>
        /// <response code="200">The organisation was updated.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such organisation.</response>
        /// <response code="422">The state or the country is not in the lists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.ParishAcutis.UpdateOrganization)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Organization.UpdateOrganizationSummary, Description = ParishAcutisSwaggerOperationDocs.Organization.UpdateOrganizationDescription)]
        public async Task<IActionResult> UpdateOrganization([FromBody] OrganizationUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateOrganizationAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Uploads an organisation's logo.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo upload of the organisation form (after the organisation is saved, with its id).
        /// Request Flow: Client API PUT -> OrganizationController.SaveOrganizationLogo() -> IOrganizationService.SaveOrganizationLogoAsync() -> file and Database (optionccom_ed).
        /// Validation Details: OrganizationLogoDTOValidator runs before the action; FeatureAccessFilter needs Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOrganizationService.SaveOrganizationLogoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The organisation and the image (multipart form).</param>
        /// <returns>The outcome message.</returns>
        /// <response code="200">The logo was stored.</response>
        /// <response code="400">The image is missing, too large or not a PNG or JPEG.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such organisation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.ParishAcutis.SaveOrganizationLogo)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Organization.SaveOrganizationLogoSummary, Description = ParishAcutisSwaggerOperationDocs.Organization.SaveOrganizationLogoDescription)]
        public async Task<IActionResult> SaveOrganizationLogo([FromForm] OrganizationLogoDTO input)
        {
            return ApiResultArgs(await service.SaveOrganizationLogoAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes an organisation's logo.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove Logo of the organisation form.
        /// Request Flow: Client API DELETE -> OrganizationController.DeleteOrganizationLogo() -> IOrganizationService.DeleteOrganizationLogoAsync() -> Database (optionccom_ed) and file.
        /// Validation Details: FeatureAccessFilter needs Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOrganizationService.DeleteOrganizationLogoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="organizationId">The organisation identifier.</param>
        /// <returns>The outcome message.</returns>
        /// <response code="200">The logo was removed.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The organisation has no logo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.ParishAcutis.DeleteOrganizationLogo)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Organization.DeleteOrganizationLogoSummary, Description = ParishAcutisSwaggerOperationDocs.Organization.DeleteOrganizationLogoDescription)]
        public async Task<IActionResult> DeleteOrganizationLogo([FromQuery] int organizationId)
        {
            return ApiResultArgs(await service.DeleteOrganizationLogoAsync(organizationId), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
