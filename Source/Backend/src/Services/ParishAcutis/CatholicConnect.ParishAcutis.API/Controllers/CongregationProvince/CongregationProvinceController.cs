namespace CatholicConnect.ParishAcutis.API.Controllers.CongregationProvince
{
    /// <summary>
    /// API controller of the provinces of the congregation master (the Provinces tab of the Acutis congregation form, menu feature "Congregations").
    /// Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - ICongregationProvinceService applies the business rules and returns ResultArgs; the creator and updater are the signed-in user, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishAcutisFeature.Congregations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.ParishAcutis)]
    [SwaggerTag(ParishAcutisSwaggerOperationDocs.CongregationProvince.ControllerDescription)]
    public class CongregationProvinceController(ICongregationProvinceService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the provinces of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Provinces tab list (server-side paging, search and sort).
        /// Request Flow: Client API GET -> CongregationProvinceController.GetProvinces() -> ICongregationProvinceService.GetProvinceListAsync() -> Database.
        /// Validation Details: CongregationProvinceQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationProvinceService.GetProvinceListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationProvinceListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The congregation, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetProvinces)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.CongregationProvince.GetProvincesSummary, Description = ParishAcutisSwaggerOperationDocs.CongregationProvince.GetProvincesDescription)]
        public async Task<IActionResult> GetProvinces([FromQuery] CongregationProvinceQueryDTO query)
        {
            return ApiResultArgs(await service.GetProvinceListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one province.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the province form.
        /// Request Flow: Client API GET -> CongregationProvinceController.GetProvince() -> ICongregationProvinceService.GetProvinceByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationProvinceService.GetProvinceByIdAsync().
        /// Response Details: Standard ResultArgs holding a CongregationProvinceResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The province identifier.</param>
        /// <returns>The province.</returns>
        /// <response code="200">The province.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such province.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetProvince)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.CongregationProvince.GetProvinceSummary, Description = ParishAcutisSwaggerOperationDocs.CongregationProvince.GetProvinceDescription)]
        public async Task<IActionResult> GetProvince([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetProvinceByIdAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a province to a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form of the Provinces tab.
        /// Request Flow: Client API POST -> CongregationProvinceController.SaveProvince() -> ICongregationProvinceService.AddProvinceAsync() -> Database.
        /// Validation Details: CongregationProvinceDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationProvinceService.AddProvinceAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The congregation and the values of the new province.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such congregation.</response>
        /// <response code="409">The congregation already has a province with this name.</response>
        /// <response code="422">The country or state is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.ParishAcutis.SaveProvince)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.CongregationProvince.SaveProvinceSummary, Description = ParishAcutisSwaggerOperationDocs.CongregationProvince.SaveProvinceDescription)]
        public async Task<IActionResult> SaveProvince([FromBody] CongregationProvinceDTO input)
        {
            return ApiResultArgs(await service.AddProvinceAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the changes to a province.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form of the Provinces tab.
        /// Request Flow: Client API PUT -> CongregationProvinceController.UpdateProvince() -> ICongregationProvinceService.UpdateProvinceAsync() -> Database.
        /// Validation Details: CongregationProvinceUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationProvinceService.UpdateProvinceAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such province.</response>
        /// <response code="409">The congregation already has a province with this name.</response>
        /// <response code="422">The country or state is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.ParishAcutis.UpdateProvince)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.CongregationProvince.UpdateProvinceSummary, Description = ParishAcutisSwaggerOperationDocs.CongregationProvince.UpdateProvinceDescription)]
        public async Task<IActionResult> UpdateProvince([FromBody] CongregationProvinceUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateProvinceAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a province.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Provinces tab.
        /// Request Flow: Client API DELETE -> CongregationProvinceController.DeleteProvince() -> ICongregationProvinceService.DeleteProvinceAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationProvinceService.DeleteProvinceAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The province identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such province.</response>
        /// <response code="409">A diocese uses the province.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.ParishAcutis.DeleteProvince)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.CongregationProvince.DeleteProvinceSummary, Description = ParishAcutisSwaggerOperationDocs.CongregationProvince.DeleteProvinceDescription)]
        public async Task<IActionResult> DeleteProvince([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteProvinceAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
