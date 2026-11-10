namespace CatholicConnect.Diocese.API.Controllers.Diocese
{
    /// <summary>
    /// API controller for the details of the signed-in user's diocese in the Diocese microservice (menu feature "Diocese").
    /// The diocese is always the one in the user's token; no action takes a diocese id.
    /// Service Responsibility:
    /// - IDioceseService applies the business rules and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Diocese)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Diocese.ControllerDescription)]
    public class DioceseController(IDioceseService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the diocese details form.
        /// Request Flow: Client API GET -> DioceseController.GetDiocese() -> IDioceseService.GetDioceseAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks Read Only or Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseService.GetDioceseAsync().
        /// Response Details: Standard ResultArgs holding a DioceseResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The diocese.</returns>
        /// <response code="200">The diocese.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The diocese does not exist.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetDiocese)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Diocese.GetDioceseSummary, Description = DioceseSwaggerOperationDocs.Diocese.GetDioceseDescription)]
        public async Task<IActionResult> GetDiocese()
        {
            return ApiResultArgs(await service.GetDioceseAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the diocese details form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the people, country and state lists.
        /// Request Flow: Client API GET -> DioceseController.GetDioceseOptions() -> IDioceseService.GetDioceseOptionsAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseService.GetDioceseOptionsAsync().
        /// Response Details: Standard ResultArgs holding a DioceseOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists of the form.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetDioceseOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Diocese.GetDioceseOptionsSummary, Description = DioceseSwaggerOperationDocs.Diocese.GetDioceseOptionsDescription)]
        public async Task<IActionResult> GetDioceseOptions()
        {
            return ApiResultArgs(await service.GetDioceseOptionsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the details of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the diocese details form.
        /// Request Flow: Client API PUT -> DioceseController.UpdateDiocese() -> IDioceseService.UpdateDioceseAsync() -> Database.
        /// Validation Details: DioceseDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseService.UpdateDioceseAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The editable columns.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">Another diocese already has this name.</response>
        /// <response code="422">A person or the state is not valid for the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateDiocese)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Diocese.UpdateDioceseSummary, Description = DioceseSwaggerOperationDocs.Diocese.UpdateDioceseDescription)]
        public async Task<IActionResult> UpdateDiocese([FromBody] DioceseDTO input)
        {
            return ApiResultArgs(await service.UpdateDioceseAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
