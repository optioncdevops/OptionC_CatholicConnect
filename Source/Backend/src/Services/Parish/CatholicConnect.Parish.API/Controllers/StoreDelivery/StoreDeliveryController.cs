namespace CatholicConnect.Parish.API.Controllers.StoreDelivery
{
    /// <summary>
    /// API controller for the delivery of the Virtual Store of the Parish microservice (menu Administration > Virtual Store, Delivery tab, feature 125): the delivery zones, the delivery
    /// queue, one delivery with its address, and the steps pack, ship, out for delivery, delivered, delivery failed and return to the parish. Every action needs a signed-in user with
    /// the right on the feature (Read for the reads, Read/Write for a change); the parish and the user are the token's. The delivery address and the phone number are personal data:
    /// the queue shows the city and ZIP code only and nothing is logged.
    /// Service Responsibility:
    /// - IStoreDeliveryService applies the business rules, maps the procedure outcomes and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.StoreDelivery)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.StoreDelivery.ControllerDescription)]
    public class StoreDeliveryController(IStoreDeliveryService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the delivery zones.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delivery Zones sub-tab (server-side paging, search, sort and the active filter).
        /// Request Flow: Client API GET -> StoreDeliveryController.GetDeliveryZones() -> IStoreDeliveryService.GetDeliveryZonesAsync() -> Database.
        /// Validation Details: StoreDeliveryZoneQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreDeliveryService.GetDeliveryZonesAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of StoreDeliveryZoneRowResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the active filter.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetDeliveryZones)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreDelivery.GetDeliveryZonesSummary, Description = ParishSwaggerOperationDocs.StoreDelivery.GetDeliveryZonesDescription)]
        public async Task<IActionResult> GetDeliveryZones([FromQuery] StoreDeliveryZoneQueryDTO query)
        {
            return ApiResultArgs(await service.GetDeliveryZonesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one delivery zone.
        /// </summary>
        /// <remarks>
        /// Purpose: The zone form.
        /// Request Flow: Client API GET -> StoreDeliveryController.GetDeliveryZone() -> IStoreDeliveryService.GetDeliveryZoneAsync() -> Database.
        /// Validation Details: StoreDeliveryZoneIdDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreDeliveryService.GetDeliveryZoneAsync().
        /// Response Details: Standard ResultArgs holding a StoreDeliveryZoneResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The zone identifier.</param>
        /// <returns>The zone.</returns>
        /// <response code="200">The zone.</response>
        /// <response code="400">The identifier is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish has no such zone.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetDeliveryZone)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreDelivery.GetDeliveryZoneSummary, Description = ParishSwaggerOperationDocs.StoreDelivery.GetDeliveryZoneDescription)]
        public async Task<IActionResult> GetDeliveryZone([FromQuery] StoreDeliveryZoneIdDTO input)
        {
            return ApiResultArgs(await service.GetDeliveryZoneAsync(input), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the delivery queue with its cards.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delivery Queue sub-tab (server-side paging, search, sort, the filters and the cards by status).
        /// Request Flow: Client API GET -> StoreDeliveryController.GetDeliveries() -> IStoreDeliveryService.GetDeliveriesAsync() -> Database.
        /// Validation Details: StoreDeliveryQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreDeliveryService.GetDeliveriesAsync().
        /// Response Details: Standard ResultArgs holding a StoreDeliveryQueueResult (a PagedResult of StoreDeliveryRowResult and the cards) with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page, the total count and the cards.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetDeliveries)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreDelivery.GetDeliveriesSummary, Description = ParishSwaggerOperationDocs.StoreDelivery.GetDeliveriesDescription)]
        public async Task<IActionResult> GetDeliveries([FromQuery] StoreDeliveryQueryDTO query)
        {
            return ApiResultArgs(await service.GetDeliveriesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one delivery order with its address, lines and history.
        /// </summary>
        /// <remarks>
        /// Purpose: The detail dialog of the delivery queue (the only place that shows the full address).
        /// Request Flow: Client API GET -> StoreDeliveryController.GetDelivery() -> IStoreDeliveryService.GetDeliveryAsync() -> Database.
        /// Validation Details: StoreOrderIdDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreDeliveryService.GetDeliveryAsync().
        /// Response Details: Standard ResultArgs holding a StoreDeliveryDetailResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The order identifier.</param>
        /// <returns>The delivery.</returns>
        /// <response code="200">The delivery.</response>
        /// <response code="400">The identifier is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish has no such delivery order.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetDelivery)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreDelivery.GetDeliverySummary, Description = ParishSwaggerOperationDocs.StoreDelivery.GetDeliveryDescription)]
        public async Task<IActionResult> GetDelivery([FromQuery] StoreOrderIdDTO input)
        {
            return ApiResultArgs(await service.GetDeliveryAsync(input), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the delivery report: the totals, the figures by zone and by carrier.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delivery Report sub-tab.
        /// Request Flow: Client API GET -> StoreDeliveryController.GetDeliveryReport() -> IStoreDeliveryService.GetDeliveryReportAsync() -> Database.
        /// Validation Details: StoreDeliveryReportQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the delivery feature.
        /// Business Logic: None at the controller level; the days default to the last 30 and are limited to 366.
        /// Service Interaction: Calls IStoreDeliveryService.GetDeliveryReportAsync().
        /// Response Details: Standard ResultArgs holding a StoreDeliveryReportResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The days.</param>
        /// <returns>The report.</returns>
        /// <response code="200">The report.</response>
        /// <response code="400">The days are invalid.</response>
        /// <response code="403">No right on the delivery feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetDeliveryReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreDelivery.GetDeliveryReportSummary, Description = ParishSwaggerOperationDocs.StoreDelivery.GetDeliveryReportDescription)]
        public async Task<IActionResult> GetDeliveryReport([FromQuery] StoreDeliveryReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetDeliveryReportAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes a delivery zone.
        /// </summary>
        /// <remarks>
        /// Purpose: The save of the zone form.
        /// Request Flow: Client API POST -> StoreDeliveryController.SaveDeliveryZone() -> IStoreDeliveryService.SaveDeliveryZoneAsync() -> Database.
        /// Validation Details: StoreDeliveryZoneSaveDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreDeliveryService.SaveDeliveryZoneAsync().
        /// Response Details: Standard ResultArgs holding the zone with status 201 ("Saved Successfully.") for a new zone or 200 ("Updated Successfully.") for a change, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The zone.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The zone was changed.</response>
        /// <response code="201">The zone was added.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish has no such zone.</response>
        /// <response code="409">The name or a ZIP prefix belongs to another zone.</response>
        /// <response code="422">A value is out of range.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveDeliveryZone)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreDelivery.SaveDeliveryZoneSummary, Description = ParishSwaggerOperationDocs.StoreDelivery.SaveDeliveryZoneDescription)]
        public async Task<IActionResult> SaveDeliveryZone([FromBody] StoreDeliveryZoneSaveDTO input)
        {
            return ApiResultArgs(await service.SaveDeliveryZoneAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Moves a delivery order to Packed.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pack button of the delivery order.
        /// Request Flow: Client API POST -> StoreDeliveryController.PackDelivery() -> IStoreDeliveryService.PackDeliveryAsync() -> Database.
        /// Validation Details: StoreDeliveryStepDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreDeliveryService.PackDeliveryAsync().
        /// Response Details: Standard ResultArgs with status 200 and "Delivery Order Packed Successfully.", or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The order and the note.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The order was packed.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish has no such delivery order.</response>
        /// <response code="409">The order cannot be packed now, is closed or is a pickup order.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.PackDelivery)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreDelivery.PackDeliverySummary, Description = ParishSwaggerOperationDocs.StoreDelivery.PackDeliveryDescription)]
        public async Task<IActionResult> PackDelivery([FromBody] StoreDeliveryStepDTO input)
        {
            return ApiResultArgs(await service.PackDeliveryAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Ships a delivery order with its carrier and tracking number.
        /// </summary>
        /// <remarks>
        /// Purpose: The Ship button of the delivery order.
        /// Request Flow: Client API POST -> StoreDeliveryController.ShipDelivery() -> IStoreDeliveryService.ShipDeliveryAsync() -> Database.
        /// Validation Details: StoreDeliveryShipDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreDeliveryService.ShipDeliveryAsync().
        /// Response Details: Standard ResultArgs with status 200 and "Delivery Order Shipped Successfully.", or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The order, the carrier, the tracking number and the note.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The order was shipped.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish has no such delivery order.</response>
        /// <response code="409">The order cannot be shipped now, is closed or is a pickup order.</response>
        /// <response code="422">The carrier is missing or the physical stock is not enough for an item (the item is answered).</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.ShipDelivery)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreDelivery.ShipDeliverySummary, Description = ParishSwaggerOperationDocs.StoreDelivery.ShipDeliveryDescription)]
        public async Task<IActionResult> ShipDelivery([FromBody] StoreDeliveryShipDTO input)
        {
            return ApiResultArgs(await service.ShipDeliveryAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Moves a delivery order to Out For Delivery.
        /// </summary>
        /// <remarks>
        /// Purpose: The Out For Delivery button of the delivery order.
        /// Request Flow: Client API POST -> StoreDeliveryController.MarkOutForDelivery() -> IStoreDeliveryService.MarkOutForDeliveryAsync() -> Database.
        /// Validation Details: StoreDeliveryStepDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreDeliveryService.MarkOutForDeliveryAsync().
        /// Response Details: Standard ResultArgs with status 200 and "Delivery Order Is Out For Delivery.", or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The order and the note.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The order is out for delivery.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish has no such delivery order.</response>
        /// <response code="409">The order cannot move to that status or is a pickup order.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.MarkOutForDelivery)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreDelivery.MarkOutForDeliverySummary, Description = ParishSwaggerOperationDocs.StoreDelivery.MarkOutForDeliveryDescription)]
        public async Task<IActionResult> MarkOutForDelivery([FromBody] StoreDeliveryStepDTO input)
        {
            return ApiResultArgs(await service.MarkOutForDeliveryAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Records the hand-over of a delivery order and the payment received.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delivered form of the delivery order (the member pays at hand-over).
        /// Request Flow: Client API POST -> StoreDeliveryController.MarkDelivered() -> IStoreDeliveryService.MarkDeliveredAsync() -> Database.
        /// Validation Details: StoreDeliveryDeliveredDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreDeliveryService.MarkDeliveredAsync().
        /// Response Details: Standard ResultArgs holding the outcome (receipt number, total, change) with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The order, the payments, the note and the key.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Delivered.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish has no such delivery order.</response>
        /// <response code="409">The submission key was used with other values, or the order cannot be delivered now, is closed or is a pickup order.</response>
        /// <response code="422">The payment is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.MarkDelivered)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreDelivery.MarkDeliveredSummary, Description = ParishSwaggerOperationDocs.StoreDelivery.MarkDeliveredDescription)]
        public async Task<IActionResult> MarkDelivered([FromBody] StoreDeliveryDeliveredDTO input)
        {
            return ApiResultArgs(await service.MarkDeliveredAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Records that a delivery failed.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delivery Failed form of the delivery order.
        /// Request Flow: Client API POST -> StoreDeliveryController.MarkDeliveryFailed() -> IStoreDeliveryService.MarkDeliveryFailedAsync() -> Database.
        /// Validation Details: StoreDeliveryFailedDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreDeliveryService.MarkDeliveryFailedAsync().
        /// Response Details: Standard ResultArgs with status 200 and "Delivery Failure Recorded Successfully.", or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The order and the reason.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The failure was recorded.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish has no such delivery order.</response>
        /// <response code="409">The order cannot move to that status or is a pickup order.</response>
        /// <response code="422">The reason is missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.MarkDeliveryFailed)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreDelivery.MarkDeliveryFailedSummary, Description = ParishSwaggerOperationDocs.StoreDelivery.MarkDeliveryFailedDescription)]
        public async Task<IActionResult> MarkDeliveryFailed([FromBody] StoreDeliveryFailedDTO input)
        {
            return ApiResultArgs(await service.MarkDeliveryFailedAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Returns a delivery order to the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Return To Parish form of the delivery order.
        /// Request Flow: Client API POST -> StoreDeliveryController.ReturnDeliveryToParish() -> IStoreDeliveryService.ReturnDeliveryToParishAsync() -> Database.
        /// Validation Details: StoreDeliveryReturnDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreDeliveryService.ReturnDeliveryToParishAsync().
        /// Response Details: Standard ResultArgs holding the units put back and the damaged units with status 200 and "Delivery Order Returned To The Parish Successfully.", or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The order, the damaged items and the note.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The order was returned to the parish.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish has no such delivery order.</response>
        /// <response code="409">The order cannot move to that status or is a pickup order.</response>
        /// <response code="422">A note is missing for a damaged item, or a damaged item is not in the order.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.ReturnDeliveryToParish)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreDelivery.ReturnDeliveryToParishSummary, Description = ParishSwaggerOperationDocs.StoreDelivery.ReturnDeliveryToParishDescription)]
        public async Task<IActionResult> ReturnDeliveryToParish([FromBody] StoreDeliveryReturnDTO input)
        {
            return ApiResultArgs(await service.ReturnDeliveryToParishAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a delivery zone.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete button of the zones list.
        /// Request Flow: Client API DELETE -> StoreDeliveryController.DeleteDeliveryZone() -> IStoreDeliveryService.DeleteDeliveryZoneAsync() -> Database.
        /// Validation Details: StoreDeliveryZoneIdDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreDeliveryService.DeleteDeliveryZoneAsync().
        /// Response Details: Standard ResultArgs with status 200 and "Deleted Successfully.", or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The zone identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The zone was deleted.</response>
        /// <response code="400">The identifier is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish has no such zone.</response>
        /// <response code="409">An open delivery order uses the zone.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteDeliveryZone)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreDelivery.DeleteDeliveryZoneSummary, Description = ParishSwaggerOperationDocs.StoreDelivery.DeleteDeliveryZoneDescription)]
        public async Task<IActionResult> DeleteDeliveryZone([FromQuery] StoreDeliveryZoneIdDTO input)
        {
            return ApiResultArgs(await service.DeleteDeliveryZoneAsync(input), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
