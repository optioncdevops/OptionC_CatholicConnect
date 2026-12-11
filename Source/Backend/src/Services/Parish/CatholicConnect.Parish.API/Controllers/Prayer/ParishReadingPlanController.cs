namespace CatholicConnect.Parish.API.Controllers.Prayer
{
    /// <summary>
    /// API controller for the staff reading plans of the Parish microservice (Prayer Content, feature 132). The parish and the user are the token's; reading needs the right on Prayer Content and
    /// saving or deleting needs Read/Write. Only the parish's own rows are listed and changed.
    /// Service Responsibility:
    /// - IParishReadingPlanService applies the business rules and returns ResultArgs.
    /// </summary>
    /// <param name="service">The reading plans service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.PrayerContent)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.ParishReadingPlan.ControllerDescription)]
    public class ParishReadingPlanController(IParishReadingPlanService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the parish's own reading plans.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list of reading plans on the Prayer Content tab.
        /// Request Flow: Client API GET -> ParishReadingPlanController.GetParishReadingPlans() -> IParishReadingPlanService.GetParishReadingPlansAsync() -> Database.
        /// Validation Details: ParishReadingPlanQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Prayer Content.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishReadingPlanService.GetParishReadingPlansAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The paging values are invalid.</response>
        /// <response code="403">No right on Prayer Content.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetParishReadingPlans)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishReadingPlan.GetParishReadingPlansSummary, Description = ParishSwaggerOperationDocs.ParishReadingPlan.GetParishReadingPlansDescription)]
        public async Task<IActionResult> GetParishReadingPlans([FromQuery] ParishReadingPlanQueryDTO query)
        {
            return ApiResultArgs(await service.GetParishReadingPlansAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one reading plan of the parish with its passages.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit button of the reading plans list loads the passages.
        /// Request Flow: Client API GET -> ParishReadingPlanController.GetParishReadingPlan() -> IParishReadingPlanService.GetParishReadingPlanAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Prayer Content; the service refuses an identifier below 1.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishReadingPlanService.GetParishReadingPlanAsync().
        /// Response Details: Standard ResultArgs holding a ParishReadingPlanDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The plan identifier.</param>
        /// <returns>The plan with its passages.</returns>
        /// <response code="200">The plan.</response>
        /// <response code="403">No right on Prayer Content.</response>
        /// <response code="404">The plan was not found.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetParishReadingPlan)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishReadingPlan.GetParishReadingPlanSummary, Description = ParishSwaggerOperationDocs.ParishReadingPlan.GetParishReadingPlanDescription)]
        public async Task<IActionResult> GetParishReadingPlan([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetParishReadingPlanAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes one of the reading plans.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Prayer Content form.
        /// Request Flow: Client API POST -> ParishReadingPlanController.SaveParishReadingPlan() -> IParishReadingPlanService.SaveParishReadingPlanAsync() -> Database.
        /// Validation Details: ParishReadingPlanDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Prayer Content.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishReadingPlanService.SaveParishReadingPlanAsync().
        /// Response Details: Standard ResultArgs with status 201 (added) or 200 (changed), or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Changed.</response>
        /// <response code="201">Added.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No Read/Write right on Prayer Content.</response>
        /// <response code="404">The row was not found.</response>
        /// <response code="409">The parish already has a row for that date and kind.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveParishReadingPlan)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishReadingPlan.SaveParishReadingPlanSummary, Description = ParishSwaggerOperationDocs.ParishReadingPlan.SaveParishReadingPlanDescription)]
        public async Task<IActionResult> SaveParishReadingPlan([FromBody] ParishReadingPlanDTO input)
        {
            return ApiResultArgs(await service.SaveParishReadingPlanAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the reading plans.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete button of the Prayer Content list.
        /// Request Flow: Client API DELETE -> ParishReadingPlanController.DeleteParishReadingPlan() -> IParishReadingPlanService.DeleteParishReadingPlanAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on Prayer Content; the service refuses an identifier below 1.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishReadingPlanService.DeleteParishReadingPlanAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on Prayer Content.</response>
        /// <response code="404">The row was not found.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteParishReadingPlan)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishReadingPlan.DeleteParishReadingPlanSummary, Description = ParishSwaggerOperationDocs.ParishReadingPlan.DeleteParishReadingPlanDescription)]
        public async Task<IActionResult> DeleteParishReadingPlan([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteParishReadingPlanAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
