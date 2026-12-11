namespace CatholicConnect.Parish.API.Controllers.Prayer
{
    /// <summary>
    /// API controller for the Eucharistic adoration hours of the Parish microservice (Prayer page, feature 131). Every signed-in parish user with the right sees a day, signs up
    /// for an hour and cancels; the parish and the user are the token's.
    /// Service Responsibility:
    /// - IAdorationService applies the business rules and returns ResultArgs.
    /// </summary>
    /// <param name="service">The adoration service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.PrayerWall)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Adoration.ControllerDescription)]
    public class AdorationController(IAdorationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns a day of adoration with its hours.
        /// </summary>
        /// <remarks>
        /// Purpose: The adoration hours grid.
        /// Request Flow: Client API GET -> AdorationController.GetAdoration() -> IAdorationService.GetAdorationAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAdorationService.GetAdorationAsync().
        /// Response Details: Standard ResultArgs holding an AdorationResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="query">The day, or none for the next day with hours.</param>
        /// <returns>The day and its hours.</returns>
        /// <response code="200">The day.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetAdoration)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Adoration.GetAdorationSummary, Description = ParishSwaggerOperationDocs.Adoration.GetAdorationDescription)]
        public async Task<IActionResult> GetAdoration([FromQuery] AdorationQueryDTO query)
        {
            return ApiResultArgs(await service.GetAdorationAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs the caller up for an adoration hour.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sign Up button of an adoration hour.
        /// Request Flow: Client API POST -> AdorationController.SignUpAdoration() -> IAdorationService.SignUpAsync() -> Database.
        /// Validation Details: AdorationDTOValidator runs before the action; FeatureAccessFilter checks the right on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAdorationService.SignUpAsync().
        /// Response Details: Standard ResultArgs with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The hour.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Signed up.</response>
        /// <response code="400">The identifier is invalid.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="404">The hour was not found.</response>
        /// <response code="409">The caller already keeps the hour.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SignUpAdoration)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Adoration.SignUpAdorationSummary, Description = ParishSwaggerOperationDocs.Adoration.SignUpAdorationDescription)]
        public async Task<IActionResult> SignUpAdoration([FromBody] AdorationDTO input)
        {
            return ApiResultArgs(await service.SignUpAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Cancels the caller's sign-up for an adoration hour.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel Sign Up button of an adoration hour.
        /// Request Flow: Client API DELETE -> AdorationController.CancelAdoration() -> IAdorationService.CancelAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Prayer Wall; the service refuses an identifier below 1.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAdorationService.CancelAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The adoration hour identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Cancelled.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="404">The caller was not signed up.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.CancelAdoration)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Adoration.CancelAdorationSummary, Description = ParishSwaggerOperationDocs.Adoration.CancelAdorationDescription)]
        public async Task<IActionResult> CancelAdoration([FromQuery] int id)
        {
            return ApiResultArgs(await service.CancelAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
