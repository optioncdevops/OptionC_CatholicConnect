namespace CatholicConnect.Donor.API.Controllers.Organization
{
    /// <summary>
    /// API controller for the organisations of the platform, for the SuperAdmin only (legacy DMS_SuperAdminController, which had no role check):
    /// list, add with the first Admin, edit, logo and the Donor and Event access rights. The role is re-checked on the server by DonorRoleAccessFilter.
    /// Service Responsibility:
    /// - IOrganizationService runs the organisation procedure, stores and serves the logos, and returns ResultArgs.
    /// </summary>
    [Authorize]
    [DonorRoleAccess(DonorRole.SuperAdmin)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.Organization.ControllerDescription)]
    public class OrganizationController(IOrganizationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation list of the SuperAdmin.
        /// Request Flow: Client API GET -> OrganizationController.GetList() -> IOrganizationService.GetListAsync() -> Database.
        /// Validation Details: OrganizationQueryDTOValidator runs before the action (paging, search, sort).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOrganizationService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of OrganizationListResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">pageNumber, pageSize, search (name prefix or id), sortBy (name, id, endDate), sortDescending.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not the SuperAdmin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetList)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Organization.GetListSummary, Description = DonorSwaggerOperationDocs.Organization.GetListDescription)]
        public async Task<IActionResult> GetList([FromQuery] OrganizationQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns every field of one organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation form in edit mode.
        /// Request Flow: Client API GET -> OrganizationController.GetById() -> IOrganizationService.GetByIdAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOrganizationService.GetByIdAsync().
        /// Response Details: Standard ResultArgs holding an OrganizationDetailResult with status 200, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The organisation.</returns>
        /// <response code="200">The organisation.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not the SuperAdmin.</response>
        /// <response code="404">The organisation is unknown.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetById)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Organization.GetByIdSummary, Description = DonorSwaggerOperationDocs.Organization.GetByIdDescription)]
        public async Task<IActionResult> GetById([FromQuery] int organizationId)
        {
            return ApiResultArgs(await service.GetByIdAsync(organizationId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the logo of an organisation as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo; the browser never receives a path.
        /// Request Flow: Client API GET -> OrganizationController.GetLogo() -> IOrganizationService.GetLogoAsync() -> Database and file folder.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOrganizationService.GetLogoAsync().
        /// Response Details: The image file (image/png, image/jpeg or image/gif) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The image file.</returns>
        /// <response code="200">The image file.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not the SuperAdmin.</response>
        /// <response code="404">The organisation is unknown, has no logo, or the file is missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetLogo)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Organization.GetLogoSummary, Description = DonorSwaggerOperationDocs.Organization.GetLogoDescription)]
        public async Task<IActionResult> GetLogo([FromQuery] int organizationId)
        {
            return ApiFileResultArgs(await service.GetLogoAsync(organizationId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the organisation access rights.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation access rights page.
        /// Request Flow: Client API GET -> OrganizationController.GetAccessRights() -> IOrganizationService.GetAccessRightsAsync() -> Database.
        /// Validation Details: OrganizationQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOrganizationService.GetAccessRightsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of OrganizationBaseResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">pageNumber, pageSize, search (name prefix or id), sortBy (name, id, endDate), sortDescending.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not the SuperAdmin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetAccessRights)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Organization.GetAccessRightsSummary, Description = DonorSwaggerOperationDocs.Organization.GetAccessRightsDescription)]
        public async Task<IActionResult> GetAccessRights([FromQuery] OrganizationQueryDTO query)
        {
            return ApiResultArgs(await service.GetAccessRightsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates an organisation and its first Admin.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Organization.
        /// Request Flow: Client API POST -> OrganizationController.Create() -> IOrganizationService.CreateAsync() -> Database.
        /// Validation Details: OrganizationCreateDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOrganizationService.CreateAsync().
        /// Response Details: Standard ResultArgs holding { outcome, organizationId } with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The organisation form, the e-mail and the first Admin's password.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The organisation was created.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not the SuperAdmin.</response>
        /// <response code="409">Another organisation has the e-mail.</response>
        /// <response code="422">The state or country is not in the look-up lists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.Create)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Organization.CreateSummary, Description = DonorSwaggerOperationDocs.Organization.CreateDescription)]
        public async Task<IActionResult> Create([FromBody] OrganizationCreateDTO input)
        {
            return ApiResultArgs(await service.CreateAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Stores the logo of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo upload of the organisation form.
        /// Request Flow: Client API POST (multipart) -> OrganizationController.UploadLogo() -> IOrganizationService.UploadLogoAsync() -> File folder and Database.
        /// Validation Details: OrganizationLogoDTOValidator runs before the action (PNG, JPG or GIF by extension and content, at most 1 MB).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOrganizationService.UploadLogoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The form fields organizationId and file.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">No file, too large, or not a PNG, JPG or GIF.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not the SuperAdmin.</response>
        /// <response code="404">The organisation is unknown.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.UploadLogo)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Organization.UploadLogoSummary, Description = DonorSwaggerOperationDocs.Organization.UploadLogoDescription)]
        public async Task<IActionResult> UploadLogo([FromForm] OrganizationLogoDTO input)
        {
            return ApiResultArgs(await service.UploadLogoAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Organization.
        /// Request Flow: Client API PUT -> OrganizationController.Update() -> IOrganizationService.UpdateAsync() -> Database.
        /// Validation Details: OrganizationUpdateDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOrganizationService.UpdateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The organisation and its form.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not the SuperAdmin.</response>
        /// <response code="404">The organisation is unknown.</response>
        /// <response code="422">The state or country is not in the look-up lists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Donor.Update)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Organization.UpdateSummary, Description = DonorSwaggerOperationDocs.Organization.UpdateDescription)]
        public async Task<IActionResult> Update([FromBody] OrganizationUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Saves the organisation access rights of one page.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the organisation access rights.
        /// Request Flow: Client API PUT -> OrganizationController.SaveAccessRights() -> IOrganizationService.SaveAccessRightsAsync() -> Database.
        /// Validation Details: OrganizationAccessDTOValidator runs before the action (1 to 100 distinct rows).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOrganizationService.SaveAccessRightsAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="input">{ items: [{ organizationId, isDmsAccess, isEventAccess }] }.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not the SuperAdmin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Donor.SaveAccessRights)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Organization.SaveAccessRightsSummary, Description = DonorSwaggerOperationDocs.Organization.SaveAccessRightsDescription)]
        public async Task<IActionResult> SaveAccessRights([FromBody] OrganizationAccessDTO input)
        {
            return ApiResultArgs(await service.SaveAccessRightsAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
