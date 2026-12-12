namespace CatholicConnect.Parish.API.Controllers.Prayer
{
    /// <summary>
    /// API controller for the votive candle of the Parish microservice (Today tab of the Prayer page, feature 131). Every signed-in parish user with the right lights a candle
    /// with a private intention; the parish and the user are the token's.
    /// Service Responsibility:
    /// - ICandleService applies the business rules and returns ResultArgs.
    /// </summary>
    /// <param name="service">The candle service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.PrayerWall)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Candle.ControllerDescription)]
    public class CandleController(ICandleService service): BaseController
    {
        #region POST Methods

        /// <summary>
        /// Lights a votive candle.
        /// </summary>
        /// <remarks>
        /// Purpose: The Light Candle button of the Today tab.
        /// Request Flow: Client API POST -> CandleController.LightCandle() -> ICandleService.LightAsync() -> Database.
        /// Validation Details: CandleDTOValidator runs before the action; FeatureAccessFilter checks the right on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICandleService.LightAsync().
        /// Response Details: Standard ResultArgs with status 201, or 400, 401, 403, 409, 500.
        /// </remarks>
        /// <param name="input">The private intention.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The candle is lit.</response>
        /// <response code="400">The intention is too long.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="409">The caller already has a candle burning.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.LightCandle)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Candle.LightCandleSummary, Description = ParishSwaggerOperationDocs.Candle.LightCandleDescription)]
        public async Task<IActionResult> LightCandle([FromBody] CandleDTO input)
        {
            return ApiResultArgs(await service.LightAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
