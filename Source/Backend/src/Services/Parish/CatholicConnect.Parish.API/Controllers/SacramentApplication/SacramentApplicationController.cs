namespace CatholicConnect.Parish.API.Controllers.SacramentApplication
{
    /// <summary>
    /// API controller of the staff side of the sacrament applications of the Parish microservice (the Sacrament Applications tab of New Registrations, script 902):
    /// the parish staff with the right on New Registrations list the applications of the Heads of Family and approve or reject them; after an approval the page
    /// opens the register form with the member.
    /// Service Responsibility:
    /// - ISacramentApplicationService applies the business rules and returns ResultArgs; the parish and the decider are the token's, never values of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.NewRegistrations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.SacramentApplication.ControllerDescription)]
    public class SacramentApplicationController(ISacramentApplicationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the sacrament applications of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sacrament Applications tab of New Registrations (server-side paging, search and filters).
        /// Request Flow: Client API GET -> SacramentApplicationController.GetSacramentApplications() -> ISacramentApplicationService.GetApplicationsAsync() -> Database.
        /// Validation Details: SacramentApplicationQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on New Registrations.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentApplicationService.GetApplicationsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of SacramentApplicationResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, the search and the filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on New Registrations.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetSacramentApplications)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentApplication.GetSacramentApplicationsSummary, Description = ParishSwaggerOperationDocs.SacramentApplication.GetSacramentApplicationsDescription)]
        public async Task<IActionResult> GetSacramentApplications([FromQuery] SacramentApplicationQueryDTO query)
        {
            return ApiResultArgs(await service.GetApplicationsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Approves a pending sacrament application of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve action of the Sacrament Applications tab.
        /// Request Flow: Client API PUT -> SacramentApplicationController.ApproveSacramentApplication() -> ISacramentApplicationService.ApproveAsync() -> Database.
        /// Validation Details: SacramentApplicationDecisionDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on New Registrations.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentApplicationService.ApproveAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The application and an optional note.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Approved.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on New Registrations.</response>
        /// <response code="404">No such application in the parish.</response>
        /// <response code="409">The application was already decided, or the sacrament is recorded by now.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.ApproveSacramentApplication)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentApplication.ApproveSacramentApplicationSummary, Description = ParishSwaggerOperationDocs.SacramentApplication.ApproveSacramentApplicationDescription)]
        public async Task<IActionResult> ApproveSacramentApplication([FromBody] SacramentApplicationDecisionDTO input)
        {
            return ApiResultArgs(await service.ApproveAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Rejects a pending sacrament application of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reject action of the Sacrament Applications tab.
        /// Request Flow: Client API PUT -> SacramentApplicationController.RejectSacramentApplication() -> ISacramentApplicationService.RejectAsync() -> Database.
        /// Validation Details: SacramentApplicationRejectDTOValidator runs before the action (the reason is required); FeatureAccessFilter checks the Read/Write right on
        /// New Registrations.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentApplicationService.RejectAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The application and the reason.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Rejected.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on New Registrations.</response>
        /// <response code="404">No such application in the parish.</response>
        /// <response code="409">The application was already decided.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.RejectSacramentApplication)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentApplication.RejectSacramentApplicationSummary, Description = ParishSwaggerOperationDocs.SacramentApplication.RejectSacramentApplicationDescription)]
        public async Task<IActionResult> RejectSacramentApplication([FromBody] SacramentApplicationRejectDTO input)
        {
            return ApiResultArgs(await service.RejectAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
