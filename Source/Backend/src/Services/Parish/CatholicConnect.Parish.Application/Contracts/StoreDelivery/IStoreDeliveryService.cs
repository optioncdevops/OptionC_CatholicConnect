namespace CatholicConnect.Parish.Application.Contracts.StoreDelivery
{
    /// <summary>
    /// Business-logic contract of the delivery of the Virtual Store (feature 125) for the Parish microservice: the delivery zones (list, one, save, delete), the delivery queue, one
    /// delivery and the steps pack, ship, out for delivery, delivered, delivery failed and return to the parish.
    /// </summary>
    public interface IStoreDeliveryService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the delivery zones.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delivery Zones sub-tab.
        /// Request Flow: StoreDeliveryController.GetDeliveryZones() -> IStoreDeliveryService.GetDeliveryZonesAsync() -> IStoreDeliveryRepository.GetZonesAsync().
        /// Validation Details: StoreDeliveryZoneQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IStoreDeliveryRepository.GetZonesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the active filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetDeliveryZonesAsync(StoreDeliveryZoneQueryDTO query);

        /// <summary>
        /// Returns one delivery zone.
        /// </summary>
        /// <remarks>
        /// Purpose: The zone form.
        /// Request Flow: StoreDeliveryController.GetDeliveryZone() -> IStoreDeliveryService.GetDeliveryZoneAsync() -> IStoreDeliveryRepository.GetZoneAsync().
        /// Validation Details: StoreDeliveryZoneIdDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The zone of the signed-in parish only.
        /// Repository Interaction: Calls IStoreDeliveryRepository.GetZoneAsync().
        /// Response Details: Success with the zone; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The zone identifier.</param>
        /// <returns>ResultArgs containing the zone.</returns>
        Task<ResultArgs> GetDeliveryZoneAsync(StoreDeliveryZoneIdDTO input);

        /// <summary>
        /// Returns one page of the delivery queue with its cards.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delivery Queue sub-tab.
        /// Request Flow: StoreDeliveryController.GetDeliveries() -> IStoreDeliveryService.GetDeliveriesAsync() -> IStoreDeliveryRepository.GetDeliveriesAsync().
        /// Validation Details: StoreDeliveryQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; the rows show the city and ZIP code only.
        /// Repository Interaction: Calls IStoreDeliveryRepository.GetDeliveriesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page with the cards; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the page and the cards.</returns>
        Task<ResultArgs> GetDeliveriesAsync(StoreDeliveryQueryDTO query);

        /// <summary>
        /// Returns one delivery order with its address, lines and history.
        /// </summary>
        /// <remarks>
        /// Purpose: The detail dialog of the delivery queue.
        /// Request Flow: StoreDeliveryController.GetDelivery() -> IStoreDeliveryService.GetDeliveryAsync() -> IStoreDeliveryRepository.GetDeliveryAsync().
        /// Validation Details: StoreOrderIdDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The delivery order of the signed-in parish only; a pickup order or another parish's order is not found. The address is never logged.
        /// Repository Interaction: Calls IStoreDeliveryRepository.GetDeliveryAsync().
        /// Response Details: Success with the delivery; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order identifier.</param>
        /// <returns>ResultArgs containing the delivery.</returns>
        Task<ResultArgs> GetDeliveryAsync(StoreOrderIdDTO input);

        /// <summary>
        /// Returns the delivery report: the totals, the figures by zone and by carrier.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delivery Report sub-tab.
        /// Request Flow: StoreDeliveryController.GetDeliveryReport() -> IStoreDeliveryService.GetDeliveryReportAsync() -> IStoreDeliveryRepository.GetReportAsync().
        /// Validation Details: StoreDeliveryReportQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the days on as given; the procedure defaults and limits them.
        /// Repository Interaction: Calls IStoreDeliveryRepository.GetReportAsync().
        /// Response Details: Success with the report; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The days.</param>
        /// <returns>ResultArgs containing the report.</returns>
        Task<ResultArgs> GetDeliveryReportAsync(StoreDeliveryReportQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes a delivery zone.
        /// </summary>
        /// <remarks>
        /// Purpose: The save of the zone form.
        /// Request Flow: StoreDeliveryController.SaveDeliveryZone() -> IStoreDeliveryService.SaveDeliveryZoneAsync() -> IStoreDeliveryRepository.SaveZoneAsync().
        /// Validation Details: StoreDeliveryZoneSaveDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure checks the prefixes and the name; a refusal about a prefix keeps the outcome as data so the screen can show the conflicting zone.
        /// Repository Interaction: Calls IStoreDeliveryRepository.SaveZoneAsync().
        /// Response Details: Created with "Saved Successfully." for a new zone, Success with "Updated Successfully." for a change; UnAuthorized; NotFound; Conflict (name or prefix in use); UnprocessableEntity (a value out of range); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The zone.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveDeliveryZoneAsync(StoreDeliveryZoneSaveDTO input);

        /// <summary>
        /// Moves a delivery order to Packed.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pack button of the delivery order.
        /// Request Flow: StoreDeliveryController.PackDelivery() -> IStoreDeliveryService.PackDeliveryAsync() -> IStoreDeliveryRepository.PackAsync().
        /// Validation Details: StoreDeliveryStepDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure moves a New or Confirmed delivery order to Packed.
        /// Repository Interaction: Calls IStoreDeliveryRepository.PackAsync().
        /// Response Details: Success with "Delivery Order Packed Successfully."; UnAuthorized; NotFound; Conflict (the move is not valid, the order is closed or it is a pickup order); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order and the note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> PackDeliveryAsync(StoreDeliveryStepDTO input);

        /// <summary>
        /// Ships a delivery order with its carrier and tracking number.
        /// </summary>
        /// <remarks>
        /// Purpose: The Ship button of the delivery order.
        /// Request Flow: StoreDeliveryController.ShipDelivery() -> IStoreDeliveryService.ShipDeliveryAsync() -> IStoreDeliveryRepository.ShipAsync().
        /// Validation Details: StoreDeliveryShipDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure deducts the stock and moves the order to Shipped; a stock refusal keeps the item as data; the member gets a notification (a failure to write it is logged and never changes the answer).
        /// Repository Interaction: Calls IStoreDeliveryRepository.ShipAsync() and IStoreOrderRepository.NotifyAsync().
        /// Response Details: Success with "Delivery Order Shipped Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity (a value out of range or not enough physical stock); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order, the carrier, the tracking number and the note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ShipDeliveryAsync(StoreDeliveryShipDTO input);

        /// <summary>
        /// Moves a delivery order to Out For Delivery.
        /// </summary>
        /// <remarks>
        /// Purpose: The Out For Delivery button of the delivery order.
        /// Request Flow: StoreDeliveryController.MarkOutForDelivery() -> IStoreDeliveryService.MarkOutForDeliveryAsync() -> IStoreDeliveryRepository.OutForDeliveryAsync().
        /// Validation Details: StoreDeliveryStepDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure moves a Shipped or Delivery Failed order to Out For Delivery.
        /// Repository Interaction: Calls IStoreDeliveryRepository.OutForDeliveryAsync().
        /// Response Details: Success with "Delivery Order Is Out For Delivery."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order and the note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> MarkOutForDeliveryAsync(StoreDeliveryStepDTO input);

        /// <summary>
        /// Records the hand-over of a delivery order and the payment received.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delivered form of the delivery order.
        /// Request Flow: StoreDeliveryController.MarkDelivered() -> IStoreDeliveryService.MarkDeliveredAsync() -> IStoreDeliveryRepository.DeliveredAsync().
        /// Validation Details: StoreDeliveryDeliveredDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure checks the payments, creates the sale and the receipt once and moves the order to Delivered; a repeated key answers the first receipt; the member gets a notification (a failure to write it is logged and never changes the answer).
        /// Repository Interaction: Calls IStoreDeliveryRepository.DeliveredAsync() and IStoreOrderRepository.NotifyAsync().
        /// Response Details: Created with "Delivery Order Delivered Successfully." and the receipt; UnAuthorized; NotFound; Conflict (key reused, move not valid, order closed); UnprocessableEntity (payment); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order, the payments, the note and the key.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> MarkDeliveredAsync(StoreDeliveryDeliveredDTO input);

        /// <summary>
        /// Records that a delivery failed.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delivery Failed form of the delivery order.
        /// Request Flow: StoreDeliveryController.MarkDeliveryFailed() -> IStoreDeliveryService.MarkDeliveryFailedAsync() -> IStoreDeliveryRepository.FailedAsync().
        /// Validation Details: StoreDeliveryFailedDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure moves a Shipped or Out For Delivery order to Delivery Failed; the reason is for the staff only.
        /// Repository Interaction: Calls IStoreDeliveryRepository.FailedAsync().
        /// Response Details: Success with "Delivery Failure Recorded Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity (reason); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> MarkDeliveryFailedAsync(StoreDeliveryFailedDTO input);

        /// <summary>
        /// Returns a delivery order to the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Return To Parish form of the delivery order.
        /// Request Flow: StoreDeliveryController.ReturnDeliveryToParish() -> IStoreDeliveryService.ReturnDeliveryToParishAsync() -> IStoreDeliveryRepository.ReturnAsync().
        /// Validation Details: StoreDeliveryReturnDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure puts the quantities back in stock except for the damaged items and moves the order to Returned To Parish.
        /// Repository Interaction: Calls IStoreDeliveryRepository.ReturnAsync().
        /// Response Details: Success with "Delivery Order Returned To The Parish Successfully." and the units; UnAuthorized; NotFound; Conflict; UnprocessableEntity (note or damaged item); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order, the damaged items and the note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ReturnDeliveryToParishAsync(StoreDeliveryReturnDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a delivery zone.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete button of the zones list.
        /// Request Flow: StoreDeliveryController.DeleteDeliveryZone() -> IStoreDeliveryService.DeleteDeliveryZoneAsync() -> IStoreDeliveryRepository.DeleteZoneAsync().
        /// Validation Details: StoreDeliveryZoneIdDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure refuses while an open delivery order uses the zone.
        /// Repository Interaction: Calls IStoreDeliveryRepository.DeleteZoneAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict (the zone is in use); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The zone identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteDeliveryZoneAsync(StoreDeliveryZoneIdDTO input);

        #endregion DELETE Methods
    }
}
