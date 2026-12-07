namespace CatholicConnect.Congregation.API.Controllers.Seminary
{
    /// <summary>
    /// API controller of Congregation Portal > Seminaries (menu feature "Seminaries", feature 15; URD 1.3, 7.1, 8.1): the Provincial adds and edits the congregation's own seminaries (the province of the account, when it has one, is recorded), creates
    /// each seminary's first Seminary Portal Administrator, activates or deactivates them. Every action
    /// needs a signed-in Provincial (ProvincialOnly: a Local Superior is refused) with the right on the feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IOwnerSeminaryService (DPCommon, shared with the Diocese portal) applies the rules and returns ResultArgs; the owner is the signed-in account's congregation, never a value of the
    ///   request.
    /// </summary>
    [Authorize]
    [FeatureAccess(CongregationFeature.Seminaries, ProvincialOnly = true)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Congregation)]
    [SwaggerTag(CongregationSwaggerOperationDocs.Seminary.ControllerDescription)]
    public class SeminaryController(IOwnerSeminaryService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the congregation's seminaries.
        /// </summary>
        /// <remarks>
        /// Purpose: The grid of the Seminaries page (server-side paging, search and sort).
        /// Request Flow: Client API GET -> SeminaryController.GetSeminaries() -> IOwnerSeminaryService.GetListAsync() -> Database.
        /// Validation Details: OwnerSeminaryQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Seminaries feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOwnerSeminaryService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of OwnerSeminaryListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Congregation.GetSeminaries)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Seminary.GetSeminariesSummary, Description = CongregationSwaggerOperationDocs.Seminary.GetSeminariesDescription)]
        public async Task<IActionResult> GetSeminaries([FromQuery] OwnerSeminaryQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one seminary of the congregation with its stages and its Administrator.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Seminary form and the seminary details.
        /// Request Flow: Client API GET -> SeminaryController.GetSeminary() -> IOwnerSeminaryService.GetByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Seminaries feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOwnerSeminaryService.GetByIdAsync().
        /// Response Details: Standard ResultArgs holding an OwnerSeminaryResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The seminary identifier.</param>
        /// <returns>The seminary.</returns>
        /// <response code="200">The seminary.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The seminary is not the congregation's.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Congregation.GetSeminary)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Seminary.GetSeminarySummary, Description = CongregationSwaggerOperationDocs.Seminary.GetSeminaryDescription)]
        public async Task<IActionResult> GetSeminary(int id)
        {
            return ApiResultArgs(await service.GetByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the Add and Edit Seminary form: dioceses, states and countries.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Located In Diocese, State and Country selects.
        /// Request Flow: Client API GET -> SeminaryController.GetSeminaryOptions() -> IOwnerSeminaryService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Seminaries feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOwnerSeminaryService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding an OwnerSeminaryOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Congregation.GetSeminaryOptions)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Seminary.GetSeminaryOptionsSummary, Description = CongregationSwaggerOperationDocs.Seminary.GetSeminaryOptionsDescription)]
        public async Task<IActionResult> GetSeminaryOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a seminary owned by the congregation with its first Seminary Portal Administrator.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Seminary.
        /// Request Flow: Client API POST -> SeminaryController.SaveSeminary() -> IOwnerSeminaryService.AddAsync() -> Database.
        /// Validation Details: OwnerSeminaryDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Seminaries feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOwnerSeminaryService.AddAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The seminary and its Administrator.</param>
        /// <returns>The new seminary id.</returns>
        /// <response code="201">The seminary was added.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The name or the Administrator e-mail is already used.</response>
        /// <response code="422">The stages do not fit the type.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Congregation.SaveSeminary)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Seminary.SaveSeminarySummary, Description = CongregationSwaggerOperationDocs.Seminary.SaveSeminaryDescription)]
        public async Task<IActionResult> SaveSeminary([FromBody] OwnerSeminaryDTO input)
        {
            return ApiResultArgs(await service.AddAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a seminary the congregation owns.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Seminary.
        /// Request Flow: Client API PUT -> SeminaryController.UpdateSeminary() -> IOwnerSeminaryService.UpdateAsync() -> Database.
        /// Validation Details: OwnerSeminaryUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Seminaries feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOwnerSeminaryService.UpdateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The seminary and its fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The seminary was changed.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The seminary is not the congregation's.</response>
        /// <response code="409">The name is already used.</response>
        /// <response code="422">The stages do not fit the type.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Congregation.UpdateSeminary)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Seminary.UpdateSeminarySummary, Description = CongregationSwaggerOperationDocs.Seminary.UpdateSeminaryDescription)]
        public async Task<IActionResult> UpdateSeminary([FromBody] OwnerSeminaryUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Activates or deactivates a seminary the congregation owns.
        /// </summary>
        /// <remarks>
        /// Purpose: Activate / Deactivate on the Seminaries list (a seminary is never deleted).
        /// Request Flow: Client API PUT -> SeminaryController.SetSeminaryStatus() -> IOwnerSeminaryService.SetStatusAsync() -> Database.
        /// Validation Details: OwnerSeminaryStatusDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Seminaries feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOwnerSeminaryService.SetStatusAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The seminary and its new status.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The status was changed.</response>
        /// <response code="400">No seminary was named.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The seminary is not the congregation's.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Congregation.SetSeminaryStatus)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Seminary.SetSeminaryStatusSummary, Description = CongregationSwaggerOperationDocs.Seminary.SetSeminaryStatusDescription)]
        public async Task<IActionResult> SetSeminaryStatus([FromBody] OwnerSeminaryStatusDTO input)
        {
            return ApiResultArgs(await service.SetStatusAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
