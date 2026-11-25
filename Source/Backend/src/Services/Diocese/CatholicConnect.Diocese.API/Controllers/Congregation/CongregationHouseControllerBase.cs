namespace CatholicConnect.Diocese.API.Controllers.Congregation
{
    /// <summary>
    /// The shared actions of the house controllers of the Religious Men and Religious Women Congregations menus (decision RC11: one base controller, two menus). Each
    /// derived controller fixes the type and carries its own menu feature (71 or 72).
    /// Service Responsibility:
    /// - ICongregationHouseService (DPCommon) applies the business rules and returns ResultArgs; the diocese and the user are the token's, the type the controller's.
    /// </summary>
    /// <param name="service">The congregation house service.</param>
    /// <param name="type">The type of the derived controller.</param>
    public abstract class CongregationHouseControllerBase(ICongregationHouseService service, CongregationType type): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the houses of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Houses tab of the Congregation Details page.
        /// Request Flow: Client API GET -> {Men|Women}CongregationHouseController.GetHouses() -> ICongregationHouseService.GetListAsync() -> Database.
        /// Validation Details: CongregationHouseQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationHouseService.GetListAsync() with the type.
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationHouseListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The presence, paging, search, sort and active filter.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetHouses)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationHouse.GetHousesSummary, Description = DioceseSwaggerOperationDocs.CongregationHouse.GetHousesDescription)]
        public async Task<IActionResult> GetHouses([FromQuery] CongregationHouseQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(type, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one house of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit House dialog.
        /// Request Flow: Client API GET -> {Men|Women}CongregationHouseController.GetHouse() -> ICongregationHouseService.GetByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationHouseService.GetByIdAsync() with the type.
        /// Response Details: Standard ResultArgs holding a CongregationHouseDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The house identifier.</param>
        /// <returns>The house.</returns>
        /// <response code="200">The house.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="404">No such house of the type in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetHouse)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationHouse.GetHouseSummary, Description = DioceseSwaggerOperationDocs.CongregationHouse.GetHouseDescription)]
        public async Task<IActionResult> GetHouse([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetByIdAsync(type, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the active house types and the active houses of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The House Type select of the house form and the House select of the document form.
        /// Request Flow: Client API GET -> {Men|Women}CongregationHouseController.GetHouseOptions() -> ICongregationHouseService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationHouseService.GetOptionsAsync() with the type.
        /// Response Details: Standard ResultArgs holding a CongregationHouseOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="presenceId">The presence.</param>
        /// <returns>The house types and the houses.</returns>
        /// <response code="200">The two lists.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetHouseOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationHouse.GetHouseOptionsSummary, Description = DioceseSwaggerOperationDocs.CongregationHouse.GetHouseOptionsDescription)]
        public async Task<IActionResult> GetHouseOptions([FromQuery] int presenceId)
        {
            return ApiResultArgs(await service.GetOptionsAsync(type, presenceId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a house to a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add House dialog.
        /// Request Flow: Client API POST -> {Men|Women}CongregationHouseController.SaveHouse() -> ICongregationHouseService.AddAsync() -> Database.
        /// Validation Details: CongregationHouseDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationHouseService.AddAsync() with the type.
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The presence and the house fields.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such congregation of the type in the diocese.</response>
        /// <response code="409">A house of the congregation has the name.</response>
        /// <response code="422">The parish is not in the diocese or the house type is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveHouse)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationHouse.SaveHouseSummary, Description = DioceseSwaggerOperationDocs.CongregationHouse.SaveHouseDescription)]
        public async Task<IActionResult> SaveHouse([FromBody] CongregationHouseDTO input)
        {
            return ApiResultArgs(await service.AddAsync(type, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a house of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit House dialog.
        /// Request Flow: Client API PUT -> {Men|Women}CongregationHouseController.UpdateHouse() -> ICongregationHouseService.UpdateAsync() -> Database.
        /// Validation Details: CongregationHouseUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationHouseService.UpdateAsync() with the type.
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The house and its fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such house of the type in the diocese.</response>
        /// <response code="409">Another house of the congregation has the name.</response>
        /// <response code="422">The parish is not in the diocese or the house type is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateHouse)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationHouse.UpdateHouseSummary, Description = DioceseSwaggerOperationDocs.CongregationHouse.UpdateHouseDescription)]
        public async Task<IActionResult> UpdateHouse([FromBody] CongregationHouseUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(type, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a house of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Houses tab.
        /// Request Flow: Client API DELETE -> {Men|Women}CongregationHouseController.DeleteHouse() -> ICongregationHouseService.DeleteAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationHouseService.DeleteAsync() with the type.
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The house identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such house of the type in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteHouse)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationHouse.DeleteHouseSummary, Description = DioceseSwaggerOperationDocs.CongregationHouse.DeleteHouseDescription)]
        public async Task<IActionResult> DeleteHouse([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAsync(type, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
