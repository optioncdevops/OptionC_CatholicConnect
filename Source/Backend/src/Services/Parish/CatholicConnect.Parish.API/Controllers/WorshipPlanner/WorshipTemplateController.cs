namespace CatholicConnect.Parish.API.Controllers.WorshipPlanner
{
    /// <summary>
    /// API controller for the worship templates of the Parish microservice (menu "Worship Templates", feature 93; P50: a template is a worship service with the
    /// template flag). A template is opened, edited and cloned through WorshipServiceController; this controller lists the templates and removes the flag. Every
    /// action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IWorshipTemplateService applies the business rules and returns ResultArgs; the parish and the user are the token's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.WorshipTemplates)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.WorshipTemplate.ControllerDescription)]
    public class WorshipTemplateController(IWorshipTemplateService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the worship templates.
        /// </summary>
        /// <remarks>
        /// Purpose: The Worship Templates grid (server-side paging, search, sort).
        /// Request Flow: Client API GET -> WorshipTemplateController.GetWorshipTemplates() -> IWorshipTemplateService.GetTemplatesAsync() -> Database.
        /// Validation Details: WorshipTemplateQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IWorshipTemplateService.GetTemplatesAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of WorshipServiceListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetWorshipTemplates)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipTemplate.GetWorshipTemplatesSummary, Description = ParishSwaggerOperationDocs.WorshipTemplate.GetWorshipTemplatesDescription)]
        public async Task<IActionResult> GetWorshipTemplates([FromQuery] WorshipTemplateQueryDTO query)
        {
            return ApiResultArgs(await service.GetTemplatesAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the template flag of a template; the service itself stays.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of the templates grid.
        /// Request Flow: Client API DELETE -> WorshipTemplateController.RemoveWorshipTemplate() -> IWorshipTemplateService.RemoveTemplateAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IWorshipTemplateService.RemoveTemplateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The template identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such template of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.RemoveWorshipTemplate)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipTemplate.RemoveWorshipTemplateSummary, Description = ParishSwaggerOperationDocs.WorshipTemplate.RemoveWorshipTemplateDescription)]
        public async Task<IActionResult> RemoveWorshipTemplate([FromQuery] int id)
        {
            return ApiResultArgs(await service.RemoveTemplateAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
