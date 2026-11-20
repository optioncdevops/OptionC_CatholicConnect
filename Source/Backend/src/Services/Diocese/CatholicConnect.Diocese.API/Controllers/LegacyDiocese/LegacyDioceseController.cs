namespace CatholicConnect.Diocese.API.Controllers.LegacyDiocese
{
    /// <summary>
    /// API controller of the calls the Diocese portal makes to the legacy OptionC Diocese API (Doc/Migration/OptionCDioceseApi/03-implementation-plan.md).
    /// The route is api/v1/Legacy/{legacyController}/{legacyAction}; the query string and the body go to the legacy route
    /// api/v1/{legacyController}/{legacyAction} unchanged.
    /// Service Responsibility:
    /// - ILegacyDioceseService allows or refuses the call (allow-list, menu right, configuration, diocese link); ILegacyDioceseForwarder sends
    ///   an allowed call with the diocese's legacy token and streams the legacy answer back.
    /// </summary>
    [Authorize]
    [NoFormValueBinding]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.LegacyDiocese.ControllerDescription)]
    public class LegacyDioceseController(ILegacyDioceseService service, ILegacyDioceseForwarder forwarder): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Forwards a GET call to the legacy API.
        /// </summary>
        /// <remarks>
        /// Purpose: Read from the legacy school system (lists, details, reports, file downloads).
        /// Request Flow: Client API GET -> LegacyDioceseController.ForwardLegacyGet() -> ILegacyDioceseService.GetForwardAccessAsync() -> ILegacyDioceseForwarder.ForwardAsync() -> legacy API.
        /// Validation Details: LegacyForwardDTOValidator runs before the action; the service checks the allow-list and the read right of the endpoint's feature.
        /// Business Logic: None at the controller level.
        /// Service Interaction: Calls ILegacyDioceseService.GetForwardAccessAsync() and ILegacyDioceseForwarder.ForwardAsync().
        /// Response Details: The legacy answer unchanged, or a ResultArgs refusal: 400, 401, 403, 404, 409, 500, 503.
        /// </remarks>
        /// <param name="input">The legacy controller and action, from the route.</param>
        /// <returns>The legacy answer or the refusal.</returns>
        /// <response code="200">The legacy answer.</response>
        /// <response code="403">No right on the endpoint's feature.</response>
        /// <response code="404">The legacy endpoint is not allowed.</response>
        /// <response code="409">The diocese is not linked to the school system.</response>
        /// <response code="503">The legacy API did not answer.</response>
        [HttpGet(ApiRouteConstants.LegacyForward)]
        [ActionName(ApiActionName.Diocese.ForwardLegacyGet)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.LegacyDiocese.ForwardLegacyGetSummary, Description = DioceseSwaggerOperationDocs.LegacyDiocese.ForwardLegacyGetDescription)]
        public async Task<IActionResult> ForwardLegacyGet([FromRoute] LegacyForwardDTO input)
        {
            return await forwarder.ForwardAsync(this, await service.GetForwardAccessAsync(input, HttpMethod.Get), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Forwards a POST call (a JSON body or a multipart file upload) to the legacy API.
        /// </summary>
        /// <remarks>
        /// Purpose: Save in the legacy school system.
        /// Request Flow: Client API POST -> LegacyDioceseController.ForwardLegacyPost() -> ILegacyDioceseService.GetForwardAccessAsync() -> ILegacyDioceseForwarder.ForwardAsync() -> legacy API.
        /// Validation Details: LegacyForwardDTOValidator runs before the action; the service checks the allow-list and the Read/Write right of the endpoint's feature. The body is not read here.
        /// Business Logic: None at the controller level.
        /// Service Interaction: Calls ILegacyDioceseService.GetForwardAccessAsync() and ILegacyDioceseForwarder.ForwardAsync().
        /// Response Details: The legacy answer unchanged, or a ResultArgs refusal: 400, 401, 403, 404, 409, 500, 503.
        /// </remarks>
        /// <param name="input">The legacy controller and action, from the route.</param>
        /// <returns>The legacy answer or the refusal.</returns>
        /// <response code="200">The legacy answer.</response>
        /// <response code="403">No Read/Write right on the endpoint's feature.</response>
        /// <response code="404">The legacy endpoint is not allowed.</response>
        /// <response code="409">The diocese is not linked to the school system.</response>
        /// <response code="503">The legacy API did not answer.</response>
        [HttpPost(ApiRouteConstants.LegacyForward)]
        [ActionName(ApiActionName.Diocese.ForwardLegacyPost)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.LegacyDiocese.ForwardLegacyPostSummary, Description = DioceseSwaggerOperationDocs.LegacyDiocese.ForwardLegacyPostDescription)]
        public async Task<IActionResult> ForwardLegacyPost([FromRoute] LegacyForwardDTO input)
        {
            return await forwarder.ForwardAsync(this, await service.GetForwardAccessAsync(input, HttpMethod.Post), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Forwards a PUT call to the legacy API.
        /// </summary>
        /// <remarks>
        /// Purpose: Update in the legacy school system.
        /// Request Flow: Client API PUT -> LegacyDioceseController.ForwardLegacyPut() -> ILegacyDioceseService.GetForwardAccessAsync() -> ILegacyDioceseForwarder.ForwardAsync() -> legacy API.
        /// Validation Details: LegacyForwardDTOValidator runs before the action; the service checks the allow-list and the Read/Write right of the endpoint's feature.
        /// Business Logic: None at the controller level.
        /// Service Interaction: Calls ILegacyDioceseService.GetForwardAccessAsync() and ILegacyDioceseForwarder.ForwardAsync().
        /// Response Details: The legacy answer unchanged, or a ResultArgs refusal: 400, 401, 403, 404, 409, 500, 503.
        /// </remarks>
        /// <param name="input">The legacy controller and action, from the route.</param>
        /// <returns>The legacy answer or the refusal.</returns>
        /// <response code="200">The legacy answer.</response>
        /// <response code="403">No Read/Write right on the endpoint's feature.</response>
        /// <response code="404">The legacy endpoint is not allowed.</response>
        /// <response code="503">The legacy API did not answer.</response>
        [HttpPut(ApiRouteConstants.LegacyForward)]
        [ActionName(ApiActionName.Diocese.ForwardLegacyPut)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.LegacyDiocese.ForwardLegacyPutSummary, Description = DioceseSwaggerOperationDocs.LegacyDiocese.ForwardLegacyPutDescription)]
        public async Task<IActionResult> ForwardLegacyPut([FromRoute] LegacyForwardDTO input)
        {
            return await forwarder.ForwardAsync(this, await service.GetForwardAccessAsync(input, HttpMethod.Put), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Forwards a DELETE call to the legacy API.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete in the legacy school system.
        /// Request Flow: Client API DELETE -> LegacyDioceseController.ForwardLegacyDelete() -> ILegacyDioceseService.GetForwardAccessAsync() -> ILegacyDioceseForwarder.ForwardAsync() -> legacy API.
        /// Validation Details: LegacyForwardDTOValidator runs before the action; the service checks the allow-list and the Read/Write right of the endpoint's feature.
        /// Business Logic: None at the controller level.
        /// Service Interaction: Calls ILegacyDioceseService.GetForwardAccessAsync() and ILegacyDioceseForwarder.ForwardAsync().
        /// Response Details: The legacy answer unchanged, or a ResultArgs refusal: 400, 401, 403, 404, 409, 500, 503.
        /// </remarks>
        /// <param name="input">The legacy controller and action, from the route.</param>
        /// <returns>The legacy answer or the refusal.</returns>
        /// <response code="200">The legacy answer.</response>
        /// <response code="403">No Read/Write right on the endpoint's feature.</response>
        /// <response code="404">The legacy endpoint is not allowed.</response>
        /// <response code="503">The legacy API did not answer.</response>
        [HttpDelete(ApiRouteConstants.LegacyForward)]
        [ActionName(ApiActionName.Diocese.ForwardLegacyDelete)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.LegacyDiocese.ForwardLegacyDeleteSummary, Description = DioceseSwaggerOperationDocs.LegacyDiocese.ForwardLegacyDeleteDescription)]
        public async Task<IActionResult> ForwardLegacyDelete([FromRoute] LegacyForwardDTO input)
        {
            return await forwarder.ForwardAsync(this, await service.GetForwardAccessAsync(input, HttpMethod.Delete), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
