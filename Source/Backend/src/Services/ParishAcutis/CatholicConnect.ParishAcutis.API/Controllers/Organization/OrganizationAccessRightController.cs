namespace CatholicConnect.ParishAcutis.API.Controllers.Organization
{
    /// <summary>
    /// API controller of the Donor and Event access of the organisations kept by the Acutis portal (menu feature "Organization Access Rights"; moved from the Donor
    /// SuperAdmin, owner decisions 2026-11-26). The data lives in optionccom_ed. Read Only may read the list, Read/Write may also save.
    /// Service Responsibility:
    /// - IOrganizationService applies the business rules and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishAcutisFeature.OrganizationAccessRights)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.ParishAcutis)]
    [SwaggerTag(ParishAcutisSwaggerOperationDocs.OrganizationAccessRight.ControllerDescription)]
    public class OrganizationAccessRightController(IOrganizationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the organisations whose Donor licence has not ended, with their access.
        /// </summary>
        /// <remarks>
        /// Purpose: The Organization Access Rights list (server-side paging, search and sort).
        /// Request Flow: Client API GET -> OrganizationAccessRightController.GetOrganizationAccessRights() -> IOrganizationService.GetAccessRightListAsync() -> Database (optionccom_ed).
        /// Validation Details: OrganizationQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOrganizationService.GetAccessRightListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of OrganizationAccessResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetOrganizationAccessRights)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.OrganizationAccessRight.GetOrganizationAccessRightsSummary, Description = ParishAcutisSwaggerOperationDocs.OrganizationAccessRight.GetOrganizationAccessRightsDescription)]
        public async Task<IActionResult> GetOrganizationAccessRights([FromQuery] OrganizationQueryDTO query)
        {
            return ApiResultArgs(await service.GetAccessRightListAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the Donor and Event access of a page of organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: The save of the Organization Access Rights page.
        /// Request Flow: Client API PUT -> OrganizationAccessRightController.SaveOrganizationAccessRights() -> IOrganizationService.SaveAccessRightsAsync() -> Database (optionccom_ed).
        /// Validation Details: OrganizationAccessDTOValidator runs before the action; FeatureAccessFilter needs Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOrganizationService.SaveAccessRightsAsync().
        /// Response Details: Standard ResultArgs holding the outcome and the rows changed with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="input">The rows to save.</param>
        /// <returns>The outcome and the rows changed.</returns>
        /// <response code="200">The access rights were saved.</response>
        /// <response code="400">The rows are invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.ParishAcutis.SaveOrganizationAccessRights)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.OrganizationAccessRight.SaveOrganizationAccessRightsSummary, Description = ParishAcutisSwaggerOperationDocs.OrganizationAccessRight.SaveOrganizationAccessRightsDescription)]
        public async Task<IActionResult> SaveOrganizationAccessRights([FromBody] OrganizationAccessDTO input)
        {
            return ApiResultArgs(await service.SaveAccessRightsAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
