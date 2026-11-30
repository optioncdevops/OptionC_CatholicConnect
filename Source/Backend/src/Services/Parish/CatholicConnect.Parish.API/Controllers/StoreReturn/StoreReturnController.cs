namespace CatholicConnect.Parish.API.Controllers.StoreReturn
{
    /// <summary>
    /// API controller for the returns and refunds of the Virtual Store of the Parish microservice (menu Administration > Virtual Store, Returns tab, feature 121, Admin and Pastor
    /// by default): the returns list and its export, one return, the sale a return starts from and the return itself with its refund record. Every action needs a signed-in user
    /// with the right on the feature (Read for the reads, Read/Write for a return); the parish and the user (the approver) are the token's.
    /// Service Responsibility:
    /// - IStoreReturnService applies the business rules, maps the procedure outcomes and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.StoreReturns)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.StoreReturn.ControllerDescription)]
    public class StoreReturnController(IStoreReturnService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the returns.
        /// </summary>
        /// <remarks>
        /// Purpose: The Returns tab (server-side paging, search, sort and the filters).
        /// Request Flow: Client API GET -> StoreReturnController.GetReturns() -> IStoreReturnService.GetReturnsAsync() -> Database.
        /// Validation Details: StoreReturnQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreReturnService.GetReturnsAsync().
        /// Response Details: Standard ResultArgs holding a StoreReturnListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page, the total count and the totals.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetReturns)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreReturn.GetReturnsSummary, Description = ParishSwaggerOperationDocs.StoreReturn.GetReturnsDescription)]
        public async Task<IActionResult> GetReturns([FromQuery] StoreReturnQueryDTO query)
        {
            return ApiResultArgs(await service.GetReturnsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one return with its lines.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a return.
        /// Request Flow: Client API GET -> StoreReturnController.GetReturn() -> IStoreReturnService.GetReturnAsync() -> Database.
        /// Validation Details: StoreReturnIdDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreReturnService.GetReturnAsync().
        /// Response Details: Standard ResultArgs holding a StoreReturnDetailResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The return.</param>
        /// <returns>The return.</returns>
        /// <response code="200">The return.</response>
        /// <response code="400">The return identifier is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish has no such return.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetReturn)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreReturn.GetReturnSummary, Description = ParishSwaggerOperationDocs.StoreReturn.GetReturnDescription)]
        public async Task<IActionResult> GetReturn([FromQuery] StoreReturnIdDTO input)
        {
            return ApiResultArgs(await service.GetReturnAsync(input), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the sale a return starts from.
        /// </summary>
        /// <remarks>
        /// Purpose: The New Return form: find the sale by receipt number and show what can still be returned.
        /// Request Flow: Client API GET -> StoreReturnController.GetSaleForReturn() -> IStoreReturnService.GetSaleForReturnAsync() -> Database.
        /// Validation Details: StoreSaleLookupDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreReturnService.GetSaleForReturnAsync().
        /// Response Details: Standard ResultArgs holding a StoreSaleDetailResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="lookup">The identifier or the receipt number.</param>
        /// <returns>The sale.</returns>
        /// <response code="200">The sale.</response>
        /// <response code="400">Neither an identifier nor a receipt number was given.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish has no such sale.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetSaleForReturn)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreReturn.GetSaleForReturnSummary, Description = ParishSwaggerOperationDocs.StoreReturn.GetSaleForReturnDescription)]
        public async Task<IActionResult> GetSaleForReturn([FromQuery] StoreSaleLookupDTO lookup)
        {
            return ApiResultArgs(await service.GetSaleForReturnAsync(lookup), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Exports the returns that match the filters to Excel.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Returns tab.
        /// Request Flow: Client API GET -> StoreReturnController.ExportReturns() -> IStoreReturnService.ExportReturnsAsync() -> Database.
        /// Validation Details: StoreReturnQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreReturnService.ExportReturnsAsync().
        /// Response Details: The .xlsx file with status 200, or the ResultArgs envelope with 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">More rows match than can be exported.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.ExportReturns)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreReturn.ExportReturnsSummary, Description = ParishSwaggerOperationDocs.StoreReturn.ExportReturnsDescription)]
        public async Task<IActionResult> ExportReturns([FromQuery] StoreReturnQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportReturnsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a return and its refund.
        /// </summary>
        /// <remarks>
        /// Purpose: Complete the New Return form; the user who saves it is the approver of the refund.
        /// Request Flow: Client API POST -> StoreReturnController.SaveReturn() -> IStoreReturnService.SaveReturnAsync() -> Database.
        /// Validation Details: StoreReturnDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreReturnService.SaveReturnAsync().
        /// Response Details: Standard ResultArgs holding the outcome (return number, refund) with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The sale, reason, refund method, lines, notes and key.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish has no such sale.</response>
        /// <response code="409">The submission key was used with other values.</response>
        /// <response code="422">The return period has passed, a quantity is too high or the method is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveReturn)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreReturn.SaveReturnSummary, Description = ParishSwaggerOperationDocs.StoreReturn.SaveReturnDescription)]
        public async Task<IActionResult> SaveReturn([FromBody] StoreReturnDTO input)
        {
            return ApiResultArgs(await service.SaveReturnAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
