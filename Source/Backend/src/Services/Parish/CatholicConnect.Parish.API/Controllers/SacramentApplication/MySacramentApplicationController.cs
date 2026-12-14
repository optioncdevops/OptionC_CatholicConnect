namespace CatholicConnect.Parish.API.Controllers.SacramentApplication
{
    /// <summary>
    /// API controller of the member's Sacrament Applications page of the Parish microservice (menu feature 312 "Sacrament Applications" under My Family, script
    /// 877): the applications of the member's own family, the form options and the application (only the Head of Family applies, for a member of the family other
    /// than the head; checked by the procedure). Every action needs a signed-in user with the right on the feature (role 10 Member has Read/Write by default).
    /// Service Responsibility:
    /// - ISacramentApplicationService applies the business rules and returns ResultArgs; the parish and the user are the signed-in user's, never values of the
    ///   request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.SacramentApplications)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.MySacramentApplication.ControllerDescription)]
    public class MySacramentApplicationController(ISacramentApplicationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the sacrament applications of the signed-in member's family.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the member's Sacrament Applications page.
        /// Request Flow: Client API GET -> MySacramentApplicationController.GetMySacramentApplications() -> ISacramentApplicationService.GetMyApplicationsAsync() -> Database.
        /// Validation Details: SacramentApplicationQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentApplicationService.GetMyApplicationsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of SacramentApplicationResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, the search and the filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMySacramentApplications)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MySacramentApplication.GetMySacramentApplicationsSummary, Description = ParishSwaggerOperationDocs.MySacramentApplication.GetMySacramentApplicationsDescription)]
        public async Task<IActionResult> GetMySacramentApplications([FromQuery] SacramentApplicationQueryDTO query)
        {
            return ApiResultArgs(await service.GetMyApplicationsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns whether the signed-in member heads the family and the members the head may apply for.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the New Application form (the members, and the sacraments each may still be applied for).
        /// Request Flow: Client API GET -> MySacramentApplicationController.GetMySacramentApplicationOptions() -> ISacramentApplicationService.GetMyOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentApplicationService.GetMyOptionsAsync().
        /// Response Details: Standard ResultArgs holding a SacramentApplicationOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The options.</returns>
        /// <response code="200">The options.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMySacramentApplicationOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MySacramentApplication.GetMySacramentApplicationOptionsSummary, Description = ParishSwaggerOperationDocs.MySacramentApplication.GetMySacramentApplicationOptionsDescription)]
        public async Task<IActionResult> GetMySacramentApplicationOptions()
        {
            return ApiResultArgs(await service.GetMyOptionsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves an application of the signed-in Head of Family for a sacrament of a family member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Send Application action of the New Application form.
        /// Request Flow: Client API POST -> MySacramentApplicationController.AddMySacramentApplication() -> ISacramentApplicationService.AddApplicationAsync() -> Database.
        /// Validation Details: SacramentApplicationDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentApplicationService.AddApplicationAsync().
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The member, the sacrament, the preferred date and the notes.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">The application was sent.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature, or the caller is not the Head of Family.</response>
        /// <response code="404">The member is not a member of the head's family that may be applied for.</response>
        /// <response code="409">The sacrament was received already, or an application is open.</response>
        /// <response code="422">Baptism (or First Holy Communion for Confirmation) is not received yet.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.AddMySacramentApplication)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MySacramentApplication.AddMySacramentApplicationSummary, Description = ParishSwaggerOperationDocs.MySacramentApplication.AddMySacramentApplicationDescription)]
        public async Task<IActionResult> AddMySacramentApplication([FromBody] SacramentApplicationDTO input)
        {
            return ApiResultArgs(await service.AddApplicationAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
