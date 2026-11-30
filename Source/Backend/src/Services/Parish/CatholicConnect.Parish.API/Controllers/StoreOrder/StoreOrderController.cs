namespace CatholicConnect.Parish.API.Controllers.StoreOrder
{
    /// <summary>
    /// API controller for the order queue of the Virtual Store of the Parish microservice (menu Administration > Virtual Store, Orders tab, feature 123): the orders list and its export,
    /// one order, the cards by status, the steps Confirmed, Packed and Ready For Pickup, the completion at pickup that creates the receipt, the cancellation and the extension of a
    /// hold. Every action needs a signed-in user with the right on the feature (Read for the reads, Read/Write for a change); the parish and the user are the token's.
    /// Service Responsibility:
    /// - IStoreOrderService applies the business rules, maps the procedure outcomes and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.StoreOrders)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.StoreOrder.ControllerDescription)]
    public class StoreOrderController(IStoreOrderService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the order queue.
        /// </summary>
        /// <remarks>
        /// Purpose: The Orders tab (server-side paging, search, sort and the filters).
        /// Request Flow: Client API GET -> StoreOrderController.GetOrders() -> IStoreOrderService.GetOrdersAsync() -> Database.
        /// Validation Details: StoreOrderQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreOrderService.GetOrdersAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of StoreOrderRowResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetOrders)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreOrder.GetOrdersSummary, Description = ParishSwaggerOperationDocs.StoreOrder.GetOrdersDescription)]
        public async Task<IActionResult> GetOrders([FromQuery] StoreOrderQueryDTO query)
        {
            return ApiResultArgs(await service.GetOrdersAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one order with its member, lines, status history and reservations.
        /// </summary>
        /// <remarks>
        /// Purpose: The order details of the Orders tab.
        /// Request Flow: Client API GET -> StoreOrderController.GetOrder() -> IStoreOrderService.GetOrderAsync() -> Database.
        /// Validation Details: StoreOrderIdDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreOrderService.GetOrderAsync().
        /// Response Details: Standard ResultArgs holding a StoreOrderDetailResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The order identifier.</param>
        /// <returns>The order.</returns>
        /// <response code="200">The order.</response>
        /// <response code="400">The identifier is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish has no such order.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetOrder)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreOrder.GetOrderSummary, Description = ParishSwaggerOperationDocs.StoreOrder.GetOrderDescription)]
        public async Task<IActionResult> GetOrder([FromQuery] StoreOrderIdDTO input)
        {
            return ApiResultArgs(await service.GetOrderAsync(input), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the cards of the order queue.
        /// </summary>
        /// <remarks>
        /// Purpose: The cards of the Orders tab.
        /// Request Flow: Client API GET -> StoreOrderController.GetOrderSummary() -> IStoreOrderService.GetOrderSummaryAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreOrderService.GetOrderSummaryAsync().
        /// Response Details: Standard ResultArgs holding a StoreOrderSummaryResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The counts.</returns>
        /// <response code="200">The counts.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetOrderSummary)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreOrder.GetOrderSummarySummary, Description = ParishSwaggerOperationDocs.StoreOrder.GetOrderSummaryDescription)]
        public async Task<IActionResult> GetOrderSummary()
        {
            return ApiResultArgs(await service.GetOrderSummaryAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Exports the orders that match the filters to Excel.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Orders tab.
        /// Request Flow: Client API GET -> StoreOrderController.ExportOrders() -> IStoreOrderService.ExportOrdersAsync() -> Database.
        /// Validation Details: StoreOrderQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreOrderService.ExportOrdersAsync().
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
        [ActionName(ApiActionName.Parish.ExportOrders)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreOrder.ExportOrdersSummary, Description = ParishSwaggerOperationDocs.StoreOrder.ExportOrdersDescription)]
        public async Task<IActionResult> ExportOrders([FromQuery] StoreOrderQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportOrdersAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Moves an order to Confirmed, Packed or Ready For Pickup.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirm, Mark Packed and Mark Ready buttons of the order.
        /// Request Flow: Client API POST -> StoreOrderController.ChangeOrderStatus() -> IStoreOrderService.ChangeOrderStatusAsync() -> Database.
        /// Validation Details: StoreOrderStatusDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreOrderService.ChangeOrderStatusAsync().
        /// Response Details: Standard ResultArgs with status 200 and "Order Status Updated Successfully.", or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The order, the new status and the note.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The status was changed.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish has no such order.</response>
        /// <response code="409">The order is closed or the move is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.ChangeOrderStatus)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreOrder.ChangeOrderStatusSummary, Description = ParishSwaggerOperationDocs.StoreOrder.ChangeOrderStatusDescription)]
        public async Task<IActionResult> ChangeOrderStatus([FromBody] StoreOrderStatusDTO input)
        {
            return ApiResultArgs(await service.ChangeOrderStatusAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Completes an order at pickup.
        /// </summary>
        /// <remarks>
        /// Purpose: The Complete Order form of the order (the member pays at the office).
        /// Request Flow: Client API POST -> StoreOrderController.CompleteOrder() -> IStoreOrderService.CompleteOrderAsync() -> Database.
        /// Validation Details: StoreOrderCompleteDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreOrderService.CompleteOrderAsync().
        /// Response Details: Standard ResultArgs holding the outcome (receipt number, total, change) with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The order, the payments, the note and the key.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Completed.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish has no such order.</response>
        /// <response code="409">The submission key was used with other values, or the order is closed or not ready.</response>
        /// <response code="422">The payment or the physical stock is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.CompleteOrder)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreOrder.CompleteOrderSummary, Description = ParishSwaggerOperationDocs.StoreOrder.CompleteOrderDescription)]
        public async Task<IActionResult> CompleteOrder([FromBody] StoreOrderCompleteDTO input)
        {
            return ApiResultArgs(await service.CompleteOrderAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Cancels an order of the queue.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel Order button of the order.
        /// Request Flow: Client API POST -> StoreOrderController.CancelOrder() -> IStoreOrderService.CancelOrderAsync() -> Database.
        /// Validation Details: StoreOrderCancelDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreOrderService.CancelOrderAsync().
        /// Response Details: Standard ResultArgs with status 200 and "Order Cancelled Successfully.", or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The order and the reason.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The order was cancelled.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish has no such order.</response>
        /// <response code="409">The order is already closed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.CancelOrder)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreOrder.CancelOrderSummary, Description = ParishSwaggerOperationDocs.StoreOrder.CancelOrderDescription)]
        public async Task<IActionResult> CancelOrder([FromBody] StoreOrderCancelDTO input)
        {
            return ApiResultArgs(await service.CancelOrderAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Extends the hold of an open order.
        /// </summary>
        /// <remarks>
        /// Purpose: The Extend Hold button of the order.
        /// Request Flow: Client API POST -> StoreOrderController.ExtendOrder() -> IStoreOrderService.ExtendOrderAsync() -> Database.
        /// Validation Details: StoreOrderExtendDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreOrderService.ExtendOrderAsync().
        /// Response Details: Standard ResultArgs holding the new end of the hold with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The order and the hours.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The hold was extended.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish has no such order.</response>
        /// <response code="409">The order is closed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.ExtendOrder)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreOrder.ExtendOrderSummary, Description = ParishSwaggerOperationDocs.StoreOrder.ExtendOrderDescription)]
        public async Task<IActionResult> ExtendOrder([FromBody] StoreOrderExtendDTO input)
        {
            return ApiResultArgs(await service.ExtendOrderAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
