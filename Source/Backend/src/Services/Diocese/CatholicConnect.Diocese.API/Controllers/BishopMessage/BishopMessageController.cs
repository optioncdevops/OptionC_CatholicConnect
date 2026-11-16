namespace CatholicConnect.Diocese.API.Controllers.BishopMessage
{
    /// <summary>
    /// API controller for the Bishop's message of the signed-in user's diocese in the Diocese microservice (menu feature "Bishop's Message").
    /// Service Responsibility:
    /// - IBishopMessageService applies the business rules and returns ResultArgs; every action is limited to the user's diocese.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.BishopMessage)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.BishopMessage.ControllerDescription)]
    public class BishopMessageController(IBishopMessageService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the Bishop's message of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Bishop's Message page.
        /// Request Flow: Client API GET -> BishopMessageController.GetMessage() -> IBishopMessageService.GetMessageAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBishopMessageService.GetMessageAsync().
        /// Response Details: Standard ResultArgs holding a BishopMessageResult (an empty message when none is saved) with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The message.</returns>
        /// <response code="200">The message.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetMessage)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.BishopMessage.GetMessageSummary, Description = DioceseSwaggerOperationDocs.BishopMessage.GetMessageDescription)]
        public async Task<IActionResult> GetMessage()
        {
            return ApiResultArgs(await service.GetMessageAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the Bishop's message of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Bishop's Message page.
        /// Request Flow: Client API PUT -> BishopMessageController.SaveMessage() -> IBishopMessageService.SaveMessageAsync() -> Database.
        /// Validation Details: BishopMessageDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBishopMessageService.SaveMessageAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="input">The message.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.SaveMessage)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.BishopMessage.SaveMessageSummary, Description = DioceseSwaggerOperationDocs.BishopMessage.SaveMessageDescription)]
        public async Task<IActionResult> SaveMessage([FromBody] BishopMessageDTO input)
        {
            return ApiResultArgs(await service.SaveMessageAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
