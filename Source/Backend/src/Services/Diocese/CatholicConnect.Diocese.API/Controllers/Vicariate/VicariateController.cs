namespace CatholicConnect.Diocese.API.Controllers.Vicariate
{
    /// <summary>
    /// API controller for the vicariates of the signed-in user's diocese in the Diocese microservice (menu feature "Vicariate").
    /// Service Responsibility:
    /// - IVicariateService applies the business rules and returns ResultArgs; every action is limited to the user's diocese.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Vicariate)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Vicariate.ControllerDescription)]
    public class VicariateController(IVicariateService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's vicariates.
        /// </summary>
        /// <remarks>
        /// Purpose: The vicariate list (server-side paging, search and sort).
        /// Request Flow: Client API GET -> VicariateController.GetVicariates() -> IVicariateService.GetVicariateListAsync() -> Database.
        /// Validation Details: VicariateQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IVicariateService.GetVicariateListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of VicariateBaseResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetVicariates)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Vicariate.GetVicariatesSummary, Description = DioceseSwaggerOperationDocs.Vicariate.GetVicariatesDescription)]
        public async Task<IActionResult> GetVicariates([FromQuery] VicariateQueryDTO query)
        {
            return ApiResultArgs(await service.GetVicariateListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one vicariate of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the vicariate edit form.
        /// Request Flow: Client API GET -> VicariateController.GetVicariate() -> IVicariateService.GetVicariateByIdAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IVicariateService.GetVicariateByIdAsync().
        /// Response Details: Standard ResultArgs holding a VicariateResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The vicariate identifier.</param>
        /// <returns>The vicariate.</returns>
        /// <response code="200">The vicariate.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such vicariate in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetVicariate)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Vicariate.GetVicariateSummary, Description = DioceseSwaggerOperationDocs.Vicariate.GetVicariateDescription)]
        public async Task<IActionResult> GetVicariate([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetVicariateByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the vicariate form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Vicar General list and tell the form whether the Id is typed.
        /// Request Flow: Client API GET -> VicariateController.GetVicariateOptions() -> IVicariateService.GetVicariateOptionsAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IVicariateService.GetVicariateOptionsAsync().
        /// Response Details: Standard ResultArgs holding a VicariateOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists of the form.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetVicariateOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Vicariate.GetVicariateOptionsSummary, Description = DioceseSwaggerOperationDocs.Vicariate.GetVicariateOptionsDescription)]
        public async Task<IActionResult> GetVicariateOptions()
        {
            return ApiResultArgs(await service.GetVicariateOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the parishes that can be added to one vicariate of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the picker of "Add Parish To The Vicariate" on the vicariate edit page.
        /// Request Flow: Client API GET -> VicariateController.GetVicariateParishOptions() -> IVicariateService.GetVicariateParishOptionsAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IVicariateService.GetVicariateParishOptionsAsync().
        /// Response Details: Standard ResultArgs holding a list of VicariateParishOptionResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="id">The vicariate identifier.</param>
        /// <returns>The parishes that can be added.</returns>
        /// <response code="200">The parishes.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetVicariateParishOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Vicariate.GetVicariateParishOptionsSummary, Description = DioceseSwaggerOperationDocs.Vicariate.GetVicariateParishOptionsDescription)]
        public async Task<IActionResult> GetVicariateParishOptions([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetVicariateParishOptionsAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a vicariate to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> VicariateController.SaveVicariate() -> IVicariateService.AddVicariateAsync() -> Database.
        /// Validation Details: VicariateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IVicariateService.AddVicariateAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The values of the new vicariate.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The id, name or e-mail is already used in the diocese.</response>
        /// <response code="422">The id is missing, or the vicar is not an active pastor of the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveVicariate)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Vicariate.SaveVicariateSummary, Description = DioceseSwaggerOperationDocs.Vicariate.SaveVicariateDescription)]
        public async Task<IActionResult> SaveVicariate([FromBody] VicariateDTO input)
        {
            return ApiResultArgs(await service.AddVicariateAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the changes to a vicariate of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> VicariateController.UpdateVicariate() -> IVicariateService.UpdateVicariateAsync() -> Database.
        /// Validation Details: VicariateUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IVicariateService.UpdateVicariateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such vicariate in the diocese.</response>
        /// <response code="409">The name or e-mail is already used in the diocese.</response>
        /// <response code="422">The vicar is not an active pastor of the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateVicariate)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Vicariate.UpdateVicariateSummary, Description = DioceseSwaggerOperationDocs.Vicariate.UpdateVicariateDescription)]
        public async Task<IActionResult> UpdateVicariate([FromBody] VicariateUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateVicariateAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Adds parishes of the diocese to a vicariate.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of "Add Parish To The Vicariate" on the vicariate edit page.
        /// Request Flow: Client API PUT -> VicariateController.AddParishesToVicariate() -> IVicariateService.AddParishesToVicariateAsync() -> Database.
        /// Validation Details: VicariateParishDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IVicariateService.AddParishesToVicariateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The vicariate and the parishes to add.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such vicariate in the diocese.</response>
        /// <response code="422">A chosen parish is not a parish of the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.AddParishesToVicariate)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Vicariate.AddParishesToVicariateSummary, Description = DioceseSwaggerOperationDocs.Vicariate.AddParishesToVicariateDescription)]
        public async Task<IActionResult> AddParishesToVicariate([FromBody] VicariateParishDTO input)
        {
            return ApiResultArgs(await service.AddParishesToVicariateAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a vicariate of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: Client API DELETE -> VicariateController.DeleteVicariate() -> IVicariateService.DeleteVicariateAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IVicariateService.DeleteVicariateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The vicariate identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such vicariate in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteVicariate)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Vicariate.DeleteVicariateSummary, Description = DioceseSwaggerOperationDocs.Vicariate.DeleteVicariateDescription)]
        public async Task<IActionResult> DeleteVicariate([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteVicariateAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
