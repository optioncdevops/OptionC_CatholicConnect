namespace CatholicConnect.Parish.Infrastructure.Interfaces.StoreDelivery
{
    /// <summary>
    /// Data-access contract of the delivery of the Virtual Store (feature 125) for the Parish microservice: the delivery zones (list, one, save, delete), the delivery queue, one
    /// delivery and the steps pack, ship, out for delivery, delivered, delivery failed and return to the parish.
    /// </summary>
    public interface IStoreDeliveryRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the delivery zones.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Delivery Zones sub-tab.
        /// Request Flow: IStoreDeliveryService.GetDeliveryZonesAsync() -> IStoreDeliveryRepository.GetZonesAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The live zones of the parish filtered, searched, sorted and paged in SQL; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.StoreDeliveryManage with ActionId DefaultNumber.One.
        /// Response Details: A PagedResult of StoreDeliveryZoneRowResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the active filter.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<StoreDeliveryZoneRowResult>> GetZonesAsync(StoreDeliveryZoneQueryDTO query);

        /// <summary>
        /// Reads one delivery zone.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the zone form.
        /// Request Flow: IStoreDeliveryService.GetDeliveryZoneAsync() -> IStoreDeliveryRepository.GetZoneAsync() -> SQL Server.
        /// Validation Details: None; the identifier DTO was validated before the action ran.
        /// Business Logic: The zone of the parish only.
        /// Repository Interaction: Runs StoredProcedure.StoreDeliveryManage with ActionId DefaultNumber.Two.
        /// Response Details: The zone, or null when the parish has no such zone.
        /// </remarks>
        /// <param name="input">The zone identifier.</param>
        /// <returns>The zone, or null.</returns>
        Task<StoreDeliveryZoneResult?> GetZoneAsync(StoreDeliveryZoneIdDTO input);

        /// <summary>
        /// Reads one page of the delivery queue with its cards.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Delivery Queue sub-tab.
        /// Request Flow: IStoreDeliveryService.GetDeliveriesAsync() -> IStoreDeliveryRepository.GetDeliveriesAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The delivery orders of the parish filtered, searched, sorted and paged in SQL; the rows show the city and ZIP code only.
        /// Repository Interaction: Runs StoredProcedure.StoreDeliveryManage with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync (the page, the count, the cards).
        /// Response Details: A StoreDeliveryQueueResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page, the total count and the cards.</returns>
        Task<StoreDeliveryQueueResult> GetDeliveriesAsync(StoreDeliveryQueryDTO query);

        /// <summary>
        /// Reads one delivery order with its address, lines and history.
        /// </summary>
        /// <remarks>
        /// Purpose: The detail dialog of the delivery queue.
        /// Request Flow: IStoreDeliveryService.GetDeliveryAsync() -> IStoreDeliveryRepository.GetDeliveryAsync() -> SQL Server.
        /// Validation Details: None; the identifier DTO was validated before the action ran.
        /// Business Logic: The delivery order of the parish only; a pickup order is not found.
        /// Repository Interaction: Runs StoredProcedure.StoreDeliveryManage with ActionId DefaultNumber.Six through IDapperHandler.QueryMultipleAsync (the header, the lines, the history).
        /// Response Details: The detail, or null.
        /// </remarks>
        /// <param name="input">The order identifier.</param>
        /// <returns>The delivery, or null.</returns>
        Task<StoreDeliveryDetailResult?> GetDeliveryAsync(StoreOrderIdDTO input);

        /// <summary>
        /// Reads the delivery report of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Delivery Report sub-tab.
        /// Request Flow: IStoreDeliveryService.GetDeliveryReportAsync() -> IStoreDeliveryRepository.GetReportAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: One procedure call counts the delivery orders placed in the range by status, zone and carrier.
        /// Repository Interaction: Runs StoredProcedure.StoreDeliveryReport through IDapperHandler.QueryMultipleAsync (totals, zones, carriers).
        /// Response Details: The report.
        /// </remarks>
        /// <param name="query">The days.</param>
        /// <returns>The report.</returns>
        Task<StoreDeliveryReportResult> GetReportAsync(StoreDeliveryReportQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes a delivery zone.
        /// </summary>
        /// <remarks>
        /// Purpose: The save of the zone form.
        /// Request Flow: IStoreDeliveryService.SaveDeliveryZoneAsync() -> IStoreDeliveryRepository.SaveZoneAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure normalises and checks the prefixes, refuses a prefix of another zone and a name in use, and saves the zone.
        /// Repository Interaction: Runs StoredProcedure.StoreDeliveryManage with ActionId DefaultNumber.Three.
        /// Response Details: The outcome row: 1 and the zone, or a refusal code.
        /// </remarks>
        /// <param name="input">The zone.</param>
        /// <returns>The outcome.</returns>
        Task<StoreDeliveryZoneOutcomeResult> SaveZoneAsync(StoreDeliveryZoneSaveDTO input);

        /// <summary>
        /// Moves a delivery order to Packed.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pack button of the delivery order.
        /// Request Flow: IStoreDeliveryService.PackDeliveryAsync() -> IStoreDeliveryRepository.PackAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure moves a New or Confirmed delivery order to Packed and writes the histories.
        /// Repository Interaction: Runs StoredProcedure.StoreDeliveryManage with ActionId DefaultNumber.Seven.
        /// Response Details: The outcome row: 1 when done, or a refusal code.
        /// </remarks>
        /// <param name="input">The order and the note.</param>
        /// <returns>The outcome.</returns>
        Task<StoreDeliveryStepOutcomeResult> PackAsync(StoreDeliveryStepDTO input);

        /// <summary>
        /// Ships a delivery order with its carrier and tracking number.
        /// </summary>
        /// <remarks>
        /// Purpose: The Ship button of the delivery order.
        /// Request Flow: IStoreDeliveryService.ShipDeliveryAsync() -> IStoreDeliveryRepository.ShipAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure deducts the stock (Delivery Dispatch), fulfils the reservations and moves the order to Shipped in one transaction.
        /// Repository Interaction: Runs StoredProcedure.StoreDeliveryManage with ActionId DefaultNumber.Eight.
        /// Response Details: The outcome row: 1 when done, or a refusal code and the item of a stock refusal.
        /// </remarks>
        /// <param name="input">The order, the carrier, the tracking number and the note.</param>
        /// <returns>The outcome.</returns>
        Task<StoreDeliveryStepOutcomeResult> ShipAsync(StoreDeliveryShipDTO input);

        /// <summary>
        /// Moves a delivery order to Out For Delivery.
        /// </summary>
        /// <remarks>
        /// Purpose: The Out For Delivery button of the delivery order.
        /// Request Flow: IStoreDeliveryService.MarkOutForDeliveryAsync() -> IStoreDeliveryRepository.OutForDeliveryAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure moves a Shipped or Delivery Failed order to Out For Delivery.
        /// Repository Interaction: Runs StoredProcedure.StoreDeliveryManage with ActionId DefaultNumber.Nine.
        /// Response Details: The outcome row: 1 when done, or a refusal code.
        /// </remarks>
        /// <param name="input">The order and the note.</param>
        /// <returns>The outcome.</returns>
        Task<StoreDeliveryStepOutcomeResult> OutForDeliveryAsync(StoreDeliveryStepDTO input);

        /// <summary>
        /// Records the hand-over of a delivery order and the payment received.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delivered form of the delivery order.
        /// Request Flow: IStoreDeliveryService.MarkDeliveredAsync() -> IStoreDeliveryRepository.DeliveredAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the payments, creates the sale and the receipt once (the delivery fee is a fee line) and moves the order to Delivered in one transaction.
        /// Repository Interaction: Runs StoredProcedure.StoreDeliveryManage with ActionId DefaultNumber.Ten.
        /// Response Details: The outcome row: 1 and the receipt, or a refusal code.
        /// </remarks>
        /// <param name="input">The order, the payments, the note and the key.</param>
        /// <returns>The outcome.</returns>
        Task<StoreDeliveryDeliveredOutcomeResult> DeliveredAsync(StoreDeliveryDeliveredDTO input);

        /// <summary>
        /// Records that a delivery failed.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delivery Failed form of the delivery order.
        /// Request Flow: IStoreDeliveryService.MarkDeliveryFailedAsync() -> IStoreDeliveryRepository.FailedAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure moves a Shipped or Out For Delivery order to Delivery Failed and keeps the reason for the staff only.
        /// Repository Interaction: Runs StoredProcedure.StoreDeliveryManage with ActionId DefaultNumber.Eleven.
        /// Response Details: The outcome row: 1 when done, or a refusal code.
        /// </remarks>
        /// <param name="input">The order and the reason.</param>
        /// <returns>The outcome.</returns>
        Task<StoreDeliveryStepOutcomeResult> FailedAsync(StoreDeliveryFailedDTO input);

        /// <summary>
        /// Returns a delivery order to the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Return To Parish form of the delivery order.
        /// Request Flow: IStoreDeliveryService.ReturnDeliveryToParishAsync() -> IStoreDeliveryRepository.ReturnAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure puts the quantities back in stock (Delivery Return) except for the damaged items and moves the order to Returned To Parish in one transaction.
        /// Repository Interaction: Runs StoredProcedure.StoreDeliveryManage with ActionId DefaultNumber.Twelve with the damaged items as a table-valued parameter.
        /// Response Details: The outcome row: 1, the units put back and the damaged units, or a refusal code.
        /// </remarks>
        /// <param name="input">The order, the damaged items and the note.</param>
        /// <returns>The outcome.</returns>
        Task<StoreDeliveryReturnOutcomeResult> ReturnAsync(StoreDeliveryReturnDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a delivery zone.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete button of the zones list.
        /// Request Flow: IStoreDeliveryService.DeleteDeliveryZoneAsync() -> IStoreDeliveryRepository.DeleteZoneAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure refuses while an open delivery order uses the zone and marks a zone that orders used as deleted instead of removing it.
        /// Repository Interaction: Runs StoredProcedure.StoreDeliveryManage with ActionId DefaultNumber.Four.
        /// Response Details: The outcome row: 1 when done, or a refusal code.
        /// </remarks>
        /// <param name="input">The zone identifier.</param>
        /// <returns>The outcome.</returns>
        Task<StoreDeliveryZoneOutcomeResult> DeleteZoneAsync(StoreDeliveryZoneIdDTO input);

        #endregion DELETE Methods
    }
}
