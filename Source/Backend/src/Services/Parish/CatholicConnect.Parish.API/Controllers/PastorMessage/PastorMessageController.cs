namespace CatholicConnect.Parish.API.Controllers.PastorMessage
{
    /// <summary>
    /// API controller for the pastor message of the Parish microservice (menu "Pastor Message", feature 91): one plain-text message per parish (P56). Every
    /// action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IPastorMessageService applies the business rules and returns ResultArgs; the parish and the user are the token's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.PastorMessage)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.PastorMessage.ControllerDescription)]
    public class PastorMessageController(IPastorMessageService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the pastor message of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pastor Message form.
        /// Request Flow: Client API GET -> PastorMessageController.GetPastorMessage() -> IPastorMessageService.GetMessageAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPastorMessageService.GetMessageAsync().
        /// Response Details: Standard ResultArgs holding PastorMessageResult (an empty message and no change when none is saved) with status 200, or 401, 403,
        /// 500.
        /// </remarks>
        /// <returns>The message.</returns>
        /// <response code="200">The message.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetPastorMessage)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.PastorMessage.GetPastorMessageSummary, Description = ParishSwaggerOperationDocs.PastorMessage.GetPastorMessageDescription)]
        public async Task<IActionResult> GetPastorMessage()
        {
            return ApiResultArgs(await service.GetMessageAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the pastor message of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Pastor Message form.
        /// Request Flow: Client API POST -> PastorMessageController.SavePastorMessage() -> IPastorMessageService.SaveMessageAsync() -> Database.
        /// Validation Details: PastorMessageDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPastorMessageService.SaveMessageAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The message.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The message is missing or too long.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SavePastorMessage)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.PastorMessage.SavePastorMessageSummary, Description = ParishSwaggerOperationDocs.PastorMessage.SavePastorMessageDescription)]
        public async Task<IActionResult> SavePastorMessage([FromBody] PastorMessageDTO input)
        {
            return ApiResultArgs(await service.SaveMessageAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
