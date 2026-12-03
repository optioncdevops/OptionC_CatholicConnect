namespace CatholicConnect.Parish.API.Controllers.StoreShop
{
    /// <summary>
    /// API controller for the member shopping of the Virtual Store of the Parish microservice (menu Administration > Virtual Store, the member tabs Shop, My Cart, My Orders, My Receipts
    /// and My Returns, feature 124): the shop options, the cart, placing an order that reserves the stock for pickup, and the orders, receipts and returns of the signed-in member.
    /// Every action needs a signed-in user with the right on the feature (Read for the reads, Read/Write for a change); the parish and the user are the token's and the member is the
    /// signed-in user's own profile, so a member sees only their own rows.
    /// Service Responsibility:
    /// - IStoreShopService applies the business rules, maps the procedure outcomes and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.StoreShopping)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.StoreShop.ControllerDescription)]
    public class StoreShopController(IStoreShopService service, IStorePaymentService payments): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the shop options of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: Decide what the shop pages show: ordering on or off, the member profile, the hold time, the limits and the tax.
        /// Request Flow: Client API GET -> StoreShopController.GetShopOptions() -> IStoreShopService.GetShopOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreShopService.GetShopOptionsAsync().
        /// Response Details: Standard ResultArgs holding a StoreShopOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The options.</returns>
        /// <response code="200">The options.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetShopOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreShop.GetShopOptionsSummary, Description = ParishSwaggerOperationDocs.StoreShop.GetShopOptionsDescription)]
        public async Task<IActionResult> GetShopOptions()
        {
            return ApiResultArgs(await service.GetShopOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the cart of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Cart tab.
        /// Request Flow: Client API GET -> StoreShopController.GetCart() -> IStoreShopService.GetCartAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreShopService.GetCartAsync().
        /// Response Details: Standard ResultArgs holding a StoreCartResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The cart.</returns>
        /// <response code="200">The cart.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCart)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreShop.GetCartSummary, Description = ParishSwaggerOperationDocs.StoreShop.GetCartDescription)]
        public async Task<IActionResult> GetCart()
        {
            return ApiResultArgs(await service.GetCartAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the orders of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Orders tab.
        /// Request Flow: Client API GET -> StoreShopController.GetMyOrders() -> IStoreShopService.GetMyOrdersAsync() -> Database.
        /// Validation Details: StoreMyOrderQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreShopService.GetMyOrdersAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of StoreMyOrderRowResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the status filter.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyOrders)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreShop.GetMyOrdersSummary, Description = ParishSwaggerOperationDocs.StoreShop.GetMyOrdersDescription)]
        public async Task<IActionResult> GetMyOrders([FromQuery] StoreMyOrderQueryDTO query)
        {
            return ApiResultArgs(await service.GetMyOrdersAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one order of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The order details of the My Orders tab.
        /// Request Flow: Client API GET -> StoreShopController.GetMyOrder() -> IStoreShopService.GetMyOrderAsync() -> Database.
        /// Validation Details: StoreOrderIdDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreShopService.GetMyOrderAsync().
        /// Response Details: Standard ResultArgs holding a StoreMyOrderDetailResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The order identifier.</param>
        /// <returns>The order.</returns>
        /// <response code="200">The order.</response>
        /// <response code="400">The identifier is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The member has no such order.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyOrder)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreShop.GetMyOrderSummary, Description = ParishSwaggerOperationDocs.StoreShop.GetMyOrderDescription)]
        public async Task<IActionResult> GetMyOrder([FromQuery] StoreOrderIdDTO input)
        {
            return ApiResultArgs(await service.GetMyOrderAsync(input), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the receipts of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Receipts tab.
        /// Request Flow: Client API GET -> StoreShopController.GetMyReceipts() -> IStoreShopService.GetMyReceiptsAsync() -> Database.
        /// Validation Details: StoreMyReceiptQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreShopService.GetMyReceiptsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of StoreMyReceiptRowResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyReceipts)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreShop.GetMyReceiptsSummary, Description = ParishSwaggerOperationDocs.StoreShop.GetMyReceiptsDescription)]
        public async Task<IActionResult> GetMyReceipts([FromQuery] StoreMyReceiptQueryDTO query)
        {
            return ApiResultArgs(await service.GetMyReceiptsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one receipt of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The receipt view and print of the My Receipts tab.
        /// Request Flow: Client API GET -> StoreShopController.GetMyReceipt() -> IStoreShopService.GetMyReceiptAsync() -> Database.
        /// Validation Details: StoreSaleLookupDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreShopService.GetMyReceiptAsync().
        /// Response Details: Standard ResultArgs holding a StoreSaleDetailResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="lookup">The sale identifier or the receipt number.</param>
        /// <returns>The sale.</returns>
        /// <response code="200">The sale.</response>
        /// <response code="400">Neither an identifier nor a receipt number was given.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The member has no such receipt.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyReceipt)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreShop.GetMyReceiptSummary, Description = ParishSwaggerOperationDocs.StoreShop.GetMyReceiptDescription)]
        public async Task<IActionResult> GetMyReceipt([FromQuery] StoreSaleLookupDTO lookup)
        {
            return ApiResultArgs(await service.GetMyReceiptAsync(lookup), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the returns of the sales of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Returns tab.
        /// Request Flow: Client API GET -> StoreShopController.GetMyReturns() -> IStoreShopService.GetMyReturnsAsync() -> Database.
        /// Validation Details: StoreMyReturnQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreShopService.GetMyReturnsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of StoreReturnBaseResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyReturns)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreShop.GetMyReturnsSummary, Description = ParishSwaggerOperationDocs.StoreShop.GetMyReturnsDescription)]
        public async Task<IActionResult> GetMyReturns([FromQuery] StoreMyReturnQueryDTO query)
        {
            return ApiResultArgs(await service.GetMyReturnsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the delivery fee of the cart of the signed-in member for a ZIP code.
        /// </summary>
        /// <remarks>
        /// Purpose: The fee line and the total of My Cart before the order is placed.
        /// Request Flow: Client API GET -> StoreShopController.GetDeliveryFee() -> IStoreShopService.GetDeliveryFeeAsync() -> Database.
        /// Validation Details: StoreDeliveryFeeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreShopService.GetDeliveryFeeAsync().
        /// Response Details: Standard ResultArgs holding a StoreDeliveryFeeResult with status 200, or 400, 401, 403, 422, 500.
        /// </remarks>
        /// <param name="query">The ZIP code.</param>
        /// <returns>The fee.</returns>
        /// <response code="200">The fee.</response>
        /// <response code="400">The ZIP code is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="422">Ordering or delivery is off, the user has no member profile, the cart is empty, payment on delivery is not allowed, or no zone covers the ZIP code.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetDeliveryFee)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreShop.GetDeliveryFeeSummary, Description = ParishSwaggerOperationDocs.StoreShop.GetDeliveryFeeDescription)]
        public async Task<IActionResult> GetDeliveryFee([FromQuery] StoreDeliveryFeeQueryDTO query)
        {
            return ApiResultArgs(await service.GetDeliveryFeeAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the delivery zones the signed-in member can order to.
        /// </summary>
        /// <remarks>
        /// Purpose: The list of zones, prefixes and fees of My Cart.
        /// Request Flow: Client API GET -> StoreShopController.GetMyDeliveryZones() -> IStoreShopService.GetDeliveryZonesAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreShopService.GetDeliveryZonesAsync().
        /// Response Details: Standard ResultArgs holding a list of StoreDeliveryZoneBaseResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The zones.</returns>
        /// <response code="200">The zones.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyDeliveryZones)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreShop.GetMyDeliveryZonesSummary, Description = ParishSwaggerOperationDocs.StoreShop.GetMyDeliveryZonesDescription)]
        public async Task<IActionResult> GetMyDeliveryZones()
        {
            return ApiResultArgs(await service.GetDeliveryZonesAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the payment status of an order of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The poll of the payment return page and My Orders (Payment Being Confirmed, Paid, Try Again).
        /// Request Flow: Client API GET -> StoreShopController.GetPaymentStatus() -> IStorePaymentService.GetPaymentStatusAsync() -> Database.
        /// Validation Details: StoreOrderIdDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; only the member's own order, and no gateway data.
        /// Service Interaction: Calls IStorePaymentService.GetPaymentStatusAsync().
        /// Response Details: Standard ResultArgs holding a StorePaymentStatusResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The order.</param>
        /// <returns>The payment status.</returns>
        /// <response code="200">The payment status.</response>
        /// <response code="400">The identifier is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The order is not the member's.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetPaymentStatus)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreShopPayment.GetPaymentStatusSummary, Description = ParishSwaggerOperationDocs.StoreShopPayment.GetPaymentStatusDescription)]
        public async Task<IActionResult> GetPaymentStatus([FromQuery] StoreOrderIdDTO input)
        {
            return ApiResultArgs(await payments.GetPaymentStatusAsync(input), APIHttpType.HttpGet);
        }
        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds, changes or removes one cart line of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add To Cart button and the quantity editor of the cart.
        /// Request Flow: Client API POST -> StoreShopController.SaveCartLine() -> IStoreShopService.SaveCartLineAsync() -> Database.
        /// Validation Details: StoreCartLineDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreShopService.SaveCartLineAsync().
        /// Response Details: Standard ResultArgs holding the number of cart lines with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The item and the quantity.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The cart was changed.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The item was not found.</response>
        /// <response code="422">Ordering is off, the user has no member profile, or a value is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveCartLine)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreShop.SaveCartLineSummary, Description = ParishSwaggerOperationDocs.StoreShop.SaveCartLineDescription)]
        public async Task<IActionResult> SaveCartLine([FromBody] StoreCartLineDTO input)
        {
            return ApiResultArgs(await service.SaveCartLineAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Empties the cart of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Clear Cart button.
        /// Request Flow: Client API POST -> StoreShopController.ClearCart() -> IStoreShopService.ClearCartAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreShopService.ClearCartAsync().
        /// Response Details: Standard ResultArgs with status 200 and "Cart Cleared Successfully.", or 401, 403, 422, 500.
        /// </remarks>
        /// <returns>The outcome.</returns>
        /// <response code="200">The cart was emptied.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="422">Ordering is off or the user has no member profile.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.ClearCart)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreShop.ClearCartSummary, Description = ParishSwaggerOperationDocs.StoreShop.ClearCartDescription)]
        public async Task<IActionResult> ClearCart()
        {
            return ApiResultArgs(await service.ClearCartAsync(), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Places an order from the cart and reserves the stock.
        /// </summary>
        /// <remarks>
        /// Purpose: The Place Order button of the cart.
        /// Request Flow: Client API POST -> StoreShopController.PlaceOrder() -> IStoreShopService.PlaceOrderAsync() -> Database.
        /// Validation Details: StoreOrderPlaceDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreShopService.PlaceOrderAsync().
        /// Response Details: Standard ResultArgs holding the outcome (order number, total, end of the hold) with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The note and the key.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The order was placed.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The submission key was used with other values.</response>
        /// <response code="422">Ordering is off, the user has no member profile, or the cart, an item, the stock or the open orders limit is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.PlaceOrder)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreShop.PlaceOrderSummary, Description = ParishSwaggerOperationDocs.StoreShop.PlaceOrderDescription)]
        public async Task<IActionResult> PlaceOrder([FromBody] StoreOrderPlaceDTO input)
        {
            return ApiResultArgs(await service.PlaceOrderAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Cancels an order of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel Order button of My Orders.
        /// Request Flow: Client API POST -> StoreShopController.CancelMyOrder() -> IStoreShopService.CancelMyOrderAsync() -> Database.
        /// Validation Details: StoreMyOrderCancelDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreShopService.CancelMyOrderAsync().
        /// Response Details: Standard ResultArgs with status 200 and "Order Cancelled Successfully.", or 400, 401, 403, 404, 409, 422, 500; cancelling is allowed while ordering is off.
        /// </remarks>
        /// <param name="input">The order and the reason.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The order was cancelled.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The member has no such order.</response>
        /// <response code="409">The order cannot be cancelled any more.</response>
        /// <response code="422">The user has no member profile.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.CancelMyOrder)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreShop.CancelMyOrderSummary, Description = ParishSwaggerOperationDocs.StoreShop.CancelMyOrderDescription)]
        public async Task<IActionResult> CancelMyOrder([FromBody] StoreMyOrderCancelDTO input)
        {
            return ApiResultArgs(await service.CancelMyOrderAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Starts the online payment of an order of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pay Now button and the step after Place Order.
        /// Request Flow: Client API POST -> StoreShopController.StartPayment() -> IStorePaymentService.StartPaymentAsync() -> Database, payment gateway.
        /// Validation Details: StorePaymentStartDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; the amount is the stored order total, never a request value.
        /// Service Interaction: Calls IStorePaymentService.StartPaymentAsync().
        /// Response Details: Standard ResultArgs holding a StorePaymentCheckoutResult (the hosted page address) with status 200, or 400, 401, 403, 404, 409, 422, 503, 500.
        /// </remarks>
        /// <param name="input">The order and the submission key.</param>
        /// <returns>The hosted page address.</returns>
        /// <response code="200">The payment was started.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The order is not the member's.</response>
        /// <response code="409">The order is not waiting for a payment.</response>
        /// <response code="422">Online payment is not available.</response>
        /// <response code="503">The payment provider is not available.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.StartPayment)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreShopPayment.StartPaymentSummary, Description = ParishSwaggerOperationDocs.StoreShopPayment.StartPaymentDescription)]
        public async Task<IActionResult> StartPayment([FromBody] StorePaymentStartDTO input)
        {
            return ApiResultArgs(await payments.StartPaymentAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Takes the payment of an order of the signed-in member with the card or bank account typed on the checkout page.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pay Now button of the checkout.
        /// Request Flow: Client API POST -> StoreShopController.PayOrder() -> IStorePaymentService.PayOrderAsync() -> Database, payment provider.
        /// Validation Details: StorePayOrderDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; the amount is the stored order total, never a request value, and the card or bank account is never stored or logged.
        /// Service Interaction: Calls IStorePaymentService.PayOrderAsync().
        /// Response Details: Standard ResultArgs holding the payment status with status 200, or 400, 401, 403, 404, 409, 422, 503, 500.
        /// </remarks>
        /// <param name="input">The order, the submission key and the card or bank account.</param>
        /// <returns>The payment status.</returns>
        /// <response code="200">The payment was taken or is being processed.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The order is not the member's.</response>
        /// <response code="409">The order is not waiting for a payment.</response>
        /// <response code="422">Online payment is not available, or the payment was declined.</response>
        /// <response code="503">The payment provider is not available.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.PayOrder)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreShopPayment.PayOrderSummary, Description = ParishSwaggerOperationDocs.StoreShopPayment.PayOrderDescription)]
        public async Task<IActionResult> PayOrder([FromBody] StorePayOrderDTO input)
        {
            return ApiResultArgs(await payments.PayOrderAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Reads the signed return of the hosted payment page as a hint.
        /// </summary>
        /// <remarks>
        /// Purpose: The payment return page of the member app.
        /// Request Flow: Client API POST -> StoreShopController.ConfirmReturn() -> IStorePaymentService.ConfirmReturnAsync() -> Database.
        /// Validation Details: StorePaymentReturnDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; the signature, its age and the member are checked, and the return never marks an order paid.
        /// Service Interaction: Calls IStorePaymentService.ConfirmReturnAsync().
        /// Response Details: Standard ResultArgs holding a StorePaymentStatusResult with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The signed return.</param>
        /// <returns>The payment status.</returns>
        /// <response code="200">The payment status.</response>
        /// <response code="400">The return is not valid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The order or the payment is not the member's.</response>
        /// <response code="422">The amount is not the stored amount.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.ConfirmReturn)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreShopPayment.ConfirmReturnSummary, Description = ParishSwaggerOperationDocs.StoreShopPayment.ConfirmReturnDescription)]
        public async Task<IActionResult> ConfirmReturn([FromBody] StorePaymentReturnDTO input)
        {
            return ApiResultArgs(await payments.ConfirmReturnAsync(input), APIHttpType.HttpPost);
        }
        #endregion POST Methods
    }
}
