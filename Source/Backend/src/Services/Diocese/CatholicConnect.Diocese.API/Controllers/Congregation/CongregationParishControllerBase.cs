namespace CatholicConnect.Diocese.API.Controllers.Congregation
{
    /// <summary>
    /// The shared actions of the parish link controllers of the Religious Men and Religious Women Congregations menus (decisions RC11 and RC13). Each derived controller
    /// fixes the type and carries its own menu feature (71 or 72); an Entrusted link is refused on the Women controller by the service.
    /// Service Responsibility:
    /// - ICongregationParishService (DPCommon) applies the business rules and returns ResultArgs; the diocese and the user are the token's, the type the controller's.
    /// </summary>
    /// <param name="service">The congregation parish link service.</param>
    /// <param name="type">The type of the derived controller.</param>
    public abstract class CongregationParishControllerBase(ICongregationParishService service, CongregationType type): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the parish links of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Parishes tab of the Congregation Details page.
        /// Request Flow: Client API GET -> {Men|Women}CongregationParishController.GetParishes() -> ICongregationParishService.GetListAsync() -> Database.
        /// Validation Details: CongregationParishQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationParishService.GetListAsync() with the type.
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationParishListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The presence, paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetParishes)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationParish.GetParishesSummary, Description = DioceseSwaggerOperationDocs.CongregationParish.GetParishesDescription)]
        public async Task<IActionResult> GetParishes([FromQuery] CongregationParishQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(type, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the parishes of the signed-in user's diocese whose name starts with the search text.
        /// </summary>
        /// <remarks>
        /// Purpose: The searchable Parish select of the Add Parish dialog and of the house form.
        /// Request Flow: Client API GET -> {Men|Women}CongregationParishController.GetParishOptions() -> ICongregationParishService.GetParishOptionsAsync() -> Database.
        /// Validation Details: CongregationParishOptionQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationParishService.GetParishOptionsAsync() with the type.
        /// Response Details: Standard ResultArgs holding a list of CongregationParishOptionResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The presence and the search text.</param>
        /// <returns>At most 20 parishes.</returns>
        /// <response code="200">The parishes.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetParishOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationParish.GetParishOptionsSummary, Description = DioceseSwaggerOperationDocs.CongregationParish.GetParishOptionsDescription)]
        public async Task<IActionResult> GetParishOptions([FromQuery] CongregationParishOptionQueryDTO query)
        {
            return ApiResultArgs(await service.GetParishOptionsAsync(type, query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Links a congregation of the type to a parish of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Parish dialog.
        /// Request Flow: Client API POST -> {Men|Women}CongregationParishController.SaveParish() -> ICongregationParishService.AddAsync() -> Database.
        /// Validation Details: CongregationParishDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationParishService.AddAsync() with the type.
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The presence, the parish and the link fields.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such congregation of the type in the diocese.</response>
        /// <response code="409">The congregation already links the parish, or the parish is already entrusted.</response>
        /// <response code="422">The parish is not in the diocese, or Entrusted on a women's congregation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveParish)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationParish.SaveParishSummary, Description = DioceseSwaggerOperationDocs.CongregationParish.SaveParishDescription)]
        public async Task<IActionResult> SaveParish([FromBody] CongregationParishDTO input)
        {
            return ApiResultArgs(await service.AddAsync(type, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a parish link of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Parish dialog.
        /// Request Flow: Client API PUT -> {Men|Women}CongregationParishController.UpdateParish() -> ICongregationParishService.UpdateAsync() -> Database.
        /// Validation Details: CongregationParishUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationParishService.UpdateAsync() with the type.
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The link and its fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such link of the type in the diocese.</response>
        /// <response code="409">The parish is already entrusted to another congregation.</response>
        /// <response code="422">Entrusted on a women's congregation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateParish)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationParish.UpdateParishSummary, Description = DioceseSwaggerOperationDocs.CongregationParish.UpdateParishDescription)]
        public async Task<IActionResult> UpdateParish([FromBody] CongregationParishUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(type, input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Ends a parish link of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the End Link dialog (the row stays, its end date is set).
        /// Request Flow: Client API PUT -> {Men|Women}CongregationParishController.EndParish() -> ICongregationParishService.EndAsync() -> Database.
        /// Validation Details: CongregationParishEndDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationParishService.EndAsync() with the type.
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The link and its end date.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Ended.</response>
        /// <response code="400">The end date is missing or before the start.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such link of the type in the diocese.</response>
        /// <response code="409">The link has already ended.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.EndParish)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationParish.EndParishSummary, Description = DioceseSwaggerOperationDocs.CongregationParish.EndParishDescription)]
        public async Task<IActionResult> EndParish([FromBody] CongregationParishEndDTO input)
        {
            return ApiResultArgs(await service.EndAsync(type, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a parish link of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Parishes tab (a link entered by mistake).
        /// Request Flow: Client API DELETE -> {Men|Women}CongregationParishController.DeleteParish() -> ICongregationParishService.DeleteAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationParishService.DeleteAsync() with the type.
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The link identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such link of the type in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteParish)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationParish.DeleteParishSummary, Description = DioceseSwaggerOperationDocs.CongregationParish.DeleteParishDescription)]
        public async Task<IActionResult> DeleteParish([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAsync(type, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
