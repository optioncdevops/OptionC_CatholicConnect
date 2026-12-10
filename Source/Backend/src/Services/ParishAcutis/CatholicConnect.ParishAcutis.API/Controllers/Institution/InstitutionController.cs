namespace CatholicConnect.ParishAcutis.API.Controllers.Institution
{
    /// <summary>
    /// API controller of the platform admin's read-only view of the institution register across every diocese (menu "Institutions", Institutions phase IN4).
    /// Every action needs a signed-in user with the right on the feature (Read Only or Read/Write); there is no write action.
    /// Service Responsibility:
    /// - IInstitutionService returns ResultArgs; no diocese scope (the Acutis portal reads every diocese), no staff contact data.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishAcutisFeature.Institutions)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.ParishAcutis)]
    [SwaggerTag(ParishAcutisSwaggerOperationDocs.Institution.ControllerDescription)]
    public class InstitutionController(IInstitutionService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the institutions of every diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Institutions list (name order by default; diocese, owner kind, type and status filters; search by the prefix of the name or the code).
        /// Request Flow: Client API GET -> InstitutionController.GetInstitutions() -> IInstitutionService.GetInstitutionListAsync() -> Database.
        /// Validation Details: InstitutionQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionService.GetInstitutionListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of InstitutionListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetInstitutions)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Institution.GetInstitutionsSummary, Description = ParishAcutisSwaggerOperationDocs.Institution.GetInstitutionsDescription)]
        public async Task<IActionResult> GetInstitutions([FromQuery] InstitutionQueryDTO query)
        {
            return ApiResultArgs(await service.GetInstitutionListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one institution, read only, with its supporting parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the read-only details page.
        /// Request Flow: Client API GET -> InstitutionController.GetInstitution() -> IInstitutionService.GetInstitutionByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature; the service refuses an id that is not positive.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionService.GetInstitutionByIdAsync().
        /// Response Details: Standard ResultArgs holding an InstitutionViewResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The institution identifier.</param>
        /// <returns>The institution and its supporting parishes.</returns>
        /// <response code="200">The details.</response>
        /// <response code="400">The id is not valid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such institution.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetInstitution)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Institution.GetInstitutionSummary, Description = ParishAcutisSwaggerOperationDocs.Institution.GetInstitutionDescription)]
        public async Task<IActionResult> GetInstitution([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetInstitutionByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the filter choices of the list: dioceses, institution types, owner kinds.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the filters of the Institutions list.
        /// Request Flow: Client API GET -> InstitutionController.GetInstitutionOptions() -> IInstitutionService.GetInstitutionOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionService.GetInstitutionOptionsAsync().
        /// Response Details: Standard ResultArgs holding an InstitutionOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The filter choices.</returns>
        /// <response code="200">The choices.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetInstitutionOptions)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Institution.GetInstitutionOptionsSummary, Description = ParishAcutisSwaggerOperationDocs.Institution.GetInstitutionOptionsDescription)]
        public async Task<IActionResult> GetInstitutionOptions()
        {
            return ApiResultArgs(await service.GetInstitutionOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the dashboard figures of the register across every diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Institutions card of the Acutis dashboard (shown only to a role with the right on the feature).
        /// Request Flow: Client API GET -> InstitutionController.GetInstitutionSummary() -> IInstitutionService.GetInstitutionSummaryAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionService.GetInstitutionSummaryAsync().
        /// Response Details: Standard ResultArgs holding an InstitutionSummaryResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The totals, the count per owner kind and the dioceses with the most institutions.</returns>
        /// <response code="200">The figures.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetInstitutionSummary)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Institution.GetInstitutionSummarySummary, Description = ParishAcutisSwaggerOperationDocs.Institution.GetInstitutionSummaryDescription)]
        public async Task<IActionResult> GetInstitutionSummary()
        {
            return ApiResultArgs(await service.GetInstitutionSummaryAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
