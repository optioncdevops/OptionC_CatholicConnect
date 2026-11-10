namespace CatholicConnect.ParishAcutis.API.Controllers.Lookup
{
    /// <summary>
    /// API controller for the country and state lists of the address forms of the ParishAcutis microservice.
    /// Reference data every signed-in user may read, so it carries [Authorize] only and no menu feature.
    /// Service Responsibility:
    /// - ILookupService returns the lists in ResultArgs.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.ParishAcutis)]
    [SwaggerTag(ParishAcutisSwaggerOperationDocs.Lookup.ControllerDescription)]
    public class LookupController(ILookupService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the active countries.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the country select of the address forms.
        /// Request Flow: Client API GET -> LookupController.GetCountries() -> ILookupService.GetCountryListAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ILookupService.GetCountryListAsync().
        /// Response Details: Standard ResultArgs holding a list of CountryResult with status 200, or 401, 500.
        /// </remarks>
        /// <returns>The countries.</returns>
        /// <response code="200">The countries.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetCountries)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Lookup.GetCountriesSummary, Description = ParishAcutisSwaggerOperationDocs.Lookup.GetCountriesDescription)]
        public async Task<IActionResult> GetCountries()
        {
            return ApiResultArgs(await service.GetCountryListAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the active states of a country.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the state select once a country is chosen.
        /// Request Flow: Client API GET -> LookupController.GetStates() -> ILookupService.GetStateListAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ILookupService.GetStateListAsync().
        /// Response Details: Standard ResultArgs holding a list of StateResult (empty for a country without states) with status 200, or 401, 500.
        /// </remarks>
        /// <param name="countryId">The country identifier.</param>
        /// <returns>The states of the country.</returns>
        /// <response code="200">The states.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetStates)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Lookup.GetStatesSummary, Description = ParishAcutisSwaggerOperationDocs.Lookup.GetStatesDescription)]
        public async Task<IActionResult> GetStates([FromQuery] int countryId)
        {
            return ApiResultArgs(await service.GetStateListAsync(countryId), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
