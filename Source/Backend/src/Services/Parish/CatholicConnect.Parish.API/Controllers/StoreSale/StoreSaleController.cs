namespace CatholicConnect.Parish.API.Controllers.StoreSale
{
    /// <summary>
    /// API controller for the physical sales of the Virtual Store of the Parish microservice (menu Administration > Virtual Store, Sales tab, feature 120): the sales history and its
    /// export, one sale for its receipt, the summary cards, the options of the New Sale form (settings of the caller, items, members) and the sale itself. Every action needs a
    /// signed-in user with the right on the feature (Read for the reads, Read/Write for a sale); the parish, the user and the role are the token's.
    /// Service Responsibility:
    /// - IStoreSaleService applies the business rules, maps the procedure outcomes and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.StoreSales)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.StoreSale.ControllerDescription)]
    public class StoreSaleController(IStoreSaleService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the sales history.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sales History tab (server-side paging, search, sort and the filters).
        /// Request Flow: Client API GET -> StoreSaleController.GetSales() -> IStoreSaleService.GetSalesAsync() -> Database.
        /// Validation Details: StoreSaleQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreSaleService.GetSalesAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of StoreSaleRowResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetSales)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreSale.GetSalesSummary, Description = ParishSwaggerOperationDocs.StoreSale.GetSalesDescription)]
        public async Task<IActionResult> GetSales([FromQuery] StoreSaleQueryDTO query)
        {
            return ApiResultArgs(await service.GetSalesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one sale with its lines, payments and returns.
        /// </summary>
        /// <remarks>
        /// Purpose: The receipt of a sale and its reprint.
        /// Request Flow: Client API GET -> StoreSaleController.GetSale() -> IStoreSaleService.GetSaleAsync() -> Database.
        /// Validation Details: StoreSaleLookupDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreSaleService.GetSaleAsync().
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
        [ActionName(ApiActionName.Parish.GetSale)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreSale.GetSaleSummary, Description = ParishSwaggerOperationDocs.StoreSale.GetSaleDescription)]
        public async Task<IActionResult> GetSale([FromQuery] StoreSaleLookupDTO lookup)
        {
            return ApiResultArgs(await service.GetSaleAsync(lookup), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the summary cards of a period.
        /// </summary>
        /// <remarks>
        /// Purpose: The cards of the Sales tab.
        /// Request Flow: Client API GET -> StoreSaleController.GetSalesSummary() -> IStoreSaleService.GetSalesSummaryAsync() -> Database.
        /// Validation Details: StoreSalesPeriodQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreSaleService.GetSalesSummaryAsync().
        /// Response Details: Standard ResultArgs holding a StoreSalesSummaryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The period.</param>
        /// <returns>The figures.</returns>
        /// <response code="200">The figures.</response>
        /// <response code="400">The period is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetSalesSummary)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreSale.GetSalesSummarySummary, Description = ParishSwaggerOperationDocs.StoreSale.GetSalesSummaryDescription)]
        public async Task<IActionResult> GetSalesSummary([FromQuery] StoreSalesPeriodQueryDTO query)
        {
            return ApiResultArgs(await service.GetSalesSummaryAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the sale options of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: The tax rate, currency, discount limit and return period of the New Sale form.
        /// Request Flow: Client API GET -> StoreSaleController.GetSaleOptions() -> IStoreSaleService.GetSaleOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreSaleService.GetSaleOptionsAsync().
        /// Response Details: Standard ResultArgs holding a StoreSaleOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The options.</returns>
        /// <response code="200">The options.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetSaleOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreSale.GetSaleOptionsSummary, Description = ParishSwaggerOperationDocs.StoreSale.GetSaleOptionsDescription)]
        public async Task<IActionResult> GetSaleOptions()
        {
            return ApiResultArgs(await service.GetSaleOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the items offered by the New Sale form.
        /// </summary>
        /// <remarks>
        /// Purpose: The item search of the New Sale form.
        /// Request Flow: Client API GET -> StoreSaleController.SearchSaleItems() -> IStoreSaleService.SearchSaleItemsAsync() -> Database.
        /// Validation Details: StoreSaleItemQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreSaleService.SearchSaleItemsAsync().
        /// Response Details: Standard ResultArgs holding a list of StoreSaleItemResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The search and the category.</param>
        /// <returns>The items.</returns>
        /// <response code="200">The items.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.SearchSaleItems)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreSale.SearchSaleItemsSummary, Description = ParishSwaggerOperationDocs.StoreSale.SearchSaleItemsDescription)]
        public async Task<IActionResult> SearchSaleItems([FromQuery] StoreSaleItemQueryDTO query)
        {
            return ApiResultArgs(await service.SearchSaleItemsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the members offered by the New Sale form.
        /// </summary>
        /// <remarks>
        /// Purpose: The member search of the New Sale form.
        /// Request Flow: Client API GET -> StoreSaleController.SearchSaleMembers() -> IStoreSaleService.SearchSaleMembersAsync() -> Database.
        /// Validation Details: StoreSaleMemberQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreSaleService.SearchSaleMembersAsync().
        /// Response Details: Standard ResultArgs holding a list of StoreSaleMemberResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The search.</param>
        /// <returns>The members.</returns>
        /// <response code="200">The members.</response>
        /// <response code="400">The search is too long.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.SearchSaleMembers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreSale.SearchSaleMembersSummary, Description = ParishSwaggerOperationDocs.StoreSale.SearchSaleMembersDescription)]
        public async Task<IActionResult> SearchSaleMembers([FromQuery] StoreSaleMemberQueryDTO query)
        {
            return ApiResultArgs(await service.SearchSaleMembersAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Exports the sales that match the filters to Excel.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Sales History tab.
        /// Request Flow: Client API GET -> StoreSaleController.ExportSales() -> IStoreSaleService.ExportSalesAsync() -> Database.
        /// Validation Details: StoreSaleQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreSaleService.ExportSalesAsync().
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
        [ActionName(ApiActionName.Parish.ExportSales)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreSale.ExportSalesSummary, Description = ParishSwaggerOperationDocs.StoreSale.ExportSalesDescription)]
        public async Task<IActionResult> ExportSales([FromQuery] StoreSaleQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportSalesAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a sale.
        /// </summary>
        /// <remarks>
        /// Purpose: Complete the New Sale form (walk-in or member, discount, tax and payments).
        /// Request Flow: Client API POST -> StoreSaleController.SaveSale() -> IStoreSaleService.SaveSaleAsync() -> Database.
        /// Validation Details: StoreSaleDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreSaleService.SaveSaleAsync().
        /// Response Details: Standard ResultArgs holding the outcome (receipt number, total, change) with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The customer, discount, lines, payments, notes and key.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The member is not a member of the parish.</response>
        /// <response code="409">The submission key was used with other values.</response>
        /// <response code="422">The discount, payment, stock or an item is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveSale)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreSale.SaveSaleSummary, Description = ParishSwaggerOperationDocs.StoreSale.SaveSaleDescription)]
        public async Task<IActionResult> SaveSale([FromBody] StoreSaleDTO input)
        {
            return ApiResultArgs(await service.SaveSaleAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
