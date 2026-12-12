namespace CatholicConnect.Parish.API.Controllers.Prayer
{
    /// <summary>
    /// API controller for the staff adoration hours of the Parish microservice (Prayer Content, feature 132). The parish and the user are the token's; reading needs the right on Prayer Content and
    /// saving or deleting needs Read/Write.
    /// Service Responsibility:
    /// - IAdorationHourService applies the business rules and returns ResultArgs.
    /// </summary>
    /// <param name="service">The adoration hours service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.PrayerContent)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.AdorationHour.ControllerDescription)]
    public class AdorationHourController(IAdorationHourService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the adoration hours of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list of adoration hours on the Prayer Content tab.
        /// Request Flow: Client API GET -> AdorationHourController.GetAdorationHours() -> IAdorationHourService.GetAdorationHoursAsync() -> Database.
        /// Validation Details: AdorationHourQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Prayer Content.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAdorationHourService.GetAdorationHoursAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The paging values are invalid.</response>
        /// <response code="403">No right on Prayer Content.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetAdorationHours)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.AdorationHour.GetAdorationHoursSummary, Description = ParishSwaggerOperationDocs.AdorationHour.GetAdorationHoursDescription)]
        public async Task<IActionResult> GetAdorationHours([FromQuery] AdorationHourQueryDTO query)
        {
            return ApiResultArgs(await service.GetAdorationHoursAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes adoration hours.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Prayer Content form.
        /// Request Flow: Client API POST -> AdorationHourController.SaveAdorationHour() -> IAdorationHourService.SaveAdorationHourAsync() -> Database.
        /// Validation Details: AdorationHourDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Prayer Content.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAdorationHourService.SaveAdorationHourAsync().
        /// Response Details: Standard ResultArgs with status 201 (added) or 200 (changed), or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Changed.</response>
        /// <response code="201">Added.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No Read/Write right on Prayer Content.</response>
        /// <response code="404">The row was not found.</response>
        /// <response code="409">The slot or the hours already exist.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveAdorationHour)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.AdorationHour.SaveAdorationHourSummary, Description = ParishSwaggerOperationDocs.AdorationHour.SaveAdorationHourDescription)]
        public async Task<IActionResult> SaveAdorationHour([FromBody] AdorationHourDTO input)
        {
            return ApiResultArgs(await service.SaveAdorationHourAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the adoration hours.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete button of the Prayer Content list.
        /// Request Flow: Client API DELETE -> AdorationHourController.DeleteAdorationHour() -> IAdorationHourService.DeleteAdorationHourAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on Prayer Content; the service refuses an identifier below 1.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAdorationHourService.DeleteAdorationHourAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on Prayer Content.</response>
        /// <response code="404">The row was not found.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteAdorationHour)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.AdorationHour.DeleteAdorationHourSummary, Description = ParishSwaggerOperationDocs.AdorationHour.DeleteAdorationHourDescription)]
        public async Task<IActionResult> DeleteAdorationHour([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAdorationHourAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
