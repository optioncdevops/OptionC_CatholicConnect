namespace CatholicConnect.Donor.API.Controllers.Lookup
{
    /// <summary>
    /// API controller for the look-up lists of the donor-app forms (states, countries, relation types). Every signed-in role may read them;
    /// the role of the token is re-checked on the server by DonorRoleAccessFilter.
    /// Service Responsibility:
    /// - ILookupService reads the lists and returns ResultArgs.
    /// </summary>
    [Authorize]
    [DonorRoleAccess(DonorRole.SuperAdmin, DonorRole.Admin, DonorRole.Donor)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.Lookup.ControllerDescription)]
    public class LookupController(ILookupService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the states.
        /// </summary>
        /// <remarks>
        /// Purpose: The state lists of the address and organisation forms.
        /// Request Flow: Client API GET -> LookupController.GetStates() -> ILookupService.GetStatesAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ILookupService.GetStatesAsync().
        /// Response Details: Standard ResultArgs holding [{ id, name, code }] with status 200, 401, 403 or 500.
        /// </remarks>
        /// <returns>The states.</returns>
        /// <response code="200">The states.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The role of the token is no longer held.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetStates)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Lookup.GetStatesSummary, Description = DonorSwaggerOperationDocs.Lookup.GetStatesDescription)]
        public async Task<IActionResult> GetStates()
        {
            return ApiResultArgs(await service.GetStatesAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the countries.
        /// </summary>
        /// <remarks>
        /// Purpose: The country lists of the address and organisation forms.
        /// Request Flow: Client API GET -> LookupController.GetCountries() -> ILookupService.GetCountriesAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ILookupService.GetCountriesAsync().
        /// Response Details: Standard ResultArgs holding [{ id, name, code }] with status 200, 401, 403 or 500.
        /// </remarks>
        /// <returns>The countries.</returns>
        /// <response code="200">The countries.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The role of the token is no longer held.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetCountries)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Lookup.GetCountriesSummary, Description = DonorSwaggerOperationDocs.Lookup.GetCountriesDescription)]
        public async Task<IActionResult> GetCountries()
        {
            return ApiResultArgs(await service.GetCountriesAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the relation types of family groups.
        /// </summary>
        /// <remarks>
        /// Purpose: The relation list of family group members.
        /// Request Flow: Client API GET -> LookupController.GetRelationTypes() -> ILookupService.GetRelationTypesAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ILookupService.GetRelationTypesAsync().
        /// Response Details: Standard ResultArgs holding [{ id, name, code }] with status 200, 401, 403 or 500.
        /// </remarks>
        /// <returns>The relation types.</returns>
        /// <response code="200">The relation types.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The role of the token is no longer held.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetRelationTypes)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Lookup.GetRelationTypesSummary, Description = DonorSwaggerOperationDocs.Lookup.GetRelationTypesDescription)]
        public async Task<IActionResult> GetRelationTypes()
        {
            return ApiResultArgs(await service.GetRelationTypesAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
