namespace CatholicConnect.Parish.Infrastructure.Repositories.StoreDelivery
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IStoreDeliveryRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_StoreDelivery_Manage through IDapperHandler with the parish and the user of UserContextData (the procedure scopes every row to the parish); only Result DTOs
    ///   leave this layer. The delivery address and the phone number are read by the detail only and are never written to a log.
    /// </summary>
    public class StoreDeliveryRepository(IDapperHandler dapperHandler, UserContextData userContext): IStoreDeliveryRepository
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
        /// Repository Interaction: Runs StoredProcedure.StoreDeliveryManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of StoreDeliveryZoneRowResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the active filter.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<StoreDeliveryZoneRowResult>> GetZonesAsync(StoreDeliveryZoneQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.One);
            parameters.Add(Params.Common.IsActive, query.IsActive, DbType.Boolean);
            StoreInventoryRepository.AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreDeliveryManage, parameters, async grid => new PagedResult<StoreDeliveryZoneRowResult>
            {
                Items = [.. await grid.ReadAsync<StoreDeliveryZoneRowResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one delivery zone.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the zone form.
        /// Request Flow: IStoreDeliveryService.GetDeliveryZoneAsync() -> IStoreDeliveryRepository.GetZoneAsync() -> SQL Server.
        /// Validation Details: None; the identifier DTO was validated before the action ran.
        /// Business Logic: The zone of the parish only.
        /// Repository Interaction: Runs StoredProcedure.StoreDeliveryManage with ActionId DefaultNumber.Two through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The zone, or null when the parish has no such zone.
        /// </remarks>
        /// <param name="input">The zone identifier.</param>
        /// <returns>The zone, or null.</returns>
        public async Task<StoreDeliveryZoneResult?> GetZoneAsync(StoreDeliveryZoneIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.StoreDelivery.ZoneId, input.ZoneId, DbType.Int32);
            var zone = await dapperHandler.QueryFirstOrDefaultAsync<StoreDeliveryZoneResult>(StoredProcedure.StoreDeliveryManage, parameters, CommandType.StoredProcedure);
            return zone;
        }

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
        public async Task<StoreDeliveryQueueResult> GetDeliveriesAsync(StoreDeliveryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.StoreOrder.OrderStatus, query.OrderStatus, DbType.Byte);
            parameters.Add(Params.StoreDelivery.ZoneId, query.ZoneId, DbType.Int32);
            parameters.Add(Params.StoreSale.DateFrom, query.DateFrom, DbType.Date);
            parameters.Add(Params.StoreSale.DateTo, query.DateTo, DbType.Date);
            StoreInventoryRepository.AddPaging(parameters, query);
            var queue = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreDeliveryManage, parameters, async grid => new StoreDeliveryQueueResult
            {
                Items = [.. await grid.ReadAsync<StoreDeliveryRowResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize,
                Cards = await grid.ReadSingleAsync<StoreDeliveryCardsResult>()
            }, CommandType.StoredProcedure);
            return queue;
        }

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
        public async Task<StoreDeliveryDetailResult?> GetDeliveryAsync(StoreOrderIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Six);
            parameters.Add(Params.StoreOrder.OrderId, input.OrderId, DbType.Int64);
            var delivery = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreDeliveryManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<StoreDeliveryHeaderResult>();
                return header is null ? null : new StoreDeliveryDetailResult
                {
                    Header = header,
                    Lines = [.. await grid.ReadAsync<StoreOrderLineResult>()],
                    History = [.. await grid.ReadAsync<StoreOrderOfficeHistoryResult>()]
                };
            }, CommandType.StoredProcedure);
            return delivery;
        }

        /// <summary>
        /// Reads the delivery report of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Delivery Report sub-tab.
        /// Request Flow: IStoreDeliveryService.GetDeliveryReportAsync() -> IStoreDeliveryRepository.GetReportAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: One procedure call counts the delivery orders placed in the range by status, zone and carrier; the procedure defaults and limits the days.
        /// Repository Interaction: Runs StoredProcedure.StoreDeliveryReport through IDapperHandler.QueryMultipleAsync (totals, zones, carriers).
        /// Response Details: The report.
        /// </remarks>
        /// <param name="query">The days.</param>
        /// <returns>The report.</returns>
        public async Task<StoreDeliveryReportResult> GetReportAsync(StoreDeliveryReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.StoreSale.DateFrom, query.DateFrom, DbType.Date);
            parameters.Add(Params.StoreSale.DateTo, query.DateTo, DbType.Date);
            var report = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreDeliveryReport, parameters, async grid => new StoreDeliveryReportResult
            {
                Totals = await grid.ReadSingleAsync<StoreDeliveryReportTotalsResult>(),
                Zones = [.. await grid.ReadAsync<StoreDeliveryReportZoneResult>()],
                Carriers = [.. await grid.ReadAsync<StoreDeliveryReportCarrierResult>()]
            }, CommandType.StoredProcedure);
            return report;
        }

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
        /// Repository Interaction: Runs StoredProcedure.StoreDeliveryManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 and the zone, or a refusal code.
        /// </remarks>
        /// <param name="input">The zone.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreDeliveryZoneOutcomeResult> SaveZoneAsync(StoreDeliveryZoneSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.StoreDelivery.ZoneId, input.ZoneId, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: StoreLimits.ZoneNameMaxLength);
            parameters.Add(Params.StoreDelivery.ZipPrefixes, input.ZipPrefixes, DbType.String, size: StoreLimits.ZipPrefixesMaxLength);
            parameters.Add(Params.StoreDelivery.Fee, input.Fee, DbType.Decimal);
            parameters.Add(Params.StoreDelivery.FreeAbove, input.FreeAbove, DbType.Decimal);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<StoreDeliveryZoneOutcomeResult>(StoredProcedure.StoreDeliveryManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Moves a delivery order to Packed.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pack button of the delivery order.
        /// Request Flow: IStoreDeliveryService.PackDeliveryAsync() -> IStoreDeliveryRepository.PackAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure moves a New or Confirmed delivery order to Packed and writes the histories.
        /// Repository Interaction: Runs StoredProcedure.StoreDeliveryManage with ActionId DefaultNumber.Seven through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 when done, or a refusal code.
        /// </remarks>
        /// <param name="input">The order and the note.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreDeliveryStepOutcomeResult> PackAsync(StoreDeliveryStepDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Seven);
            parameters.Add(Params.StoreOrder.OrderId, input.OrderId, DbType.Int64);
            parameters.Add(Params.StoreOrder.Note, input.Note, DbType.String, size: StoreLimits.DeliveryNoteMaxLength);
            using var payments = StoreSaleRepository.ToPaymentTable([]);
            using var damaged = ToDamagedTable([]);
            parameters.Add(Params.StoreSale.Payments, payments.AsTableValuedParameter(StoredProcedure.StoreSalePaymentType));
            parameters.Add(Params.StoreDelivery.Damaged, damaged.AsTableValuedParameter(StoredProcedure.StoreDeliveryDamagedType));
            var outcome = await dapperHandler.QuerySingleAsync<StoreDeliveryStepOutcomeResult>(StoredProcedure.StoreDeliveryManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Ships a delivery order with its carrier and tracking number.
        /// </summary>
        /// <remarks>
        /// Purpose: The Ship button of the delivery order.
        /// Request Flow: IStoreDeliveryService.ShipDeliveryAsync() -> IStoreDeliveryRepository.ShipAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure deducts the stock (Delivery Dispatch), fulfils the reservations and moves the order to Shipped in one transaction.
        /// Repository Interaction: Runs StoredProcedure.StoreDeliveryManage with ActionId DefaultNumber.Eight through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 when done, or a refusal code and the item of a stock refusal.
        /// </remarks>
        /// <param name="input">The order, the carrier, the tracking number and the note.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreDeliveryStepOutcomeResult> ShipAsync(StoreDeliveryShipDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Eight);
            parameters.Add(Params.StoreOrder.OrderId, input.OrderId, DbType.Int64);
            parameters.Add(Params.StoreDelivery.Carrier, input.Carrier, DbType.String, size: StoreLimits.CarrierMaxLength);
            parameters.Add(Params.StoreDelivery.TrackingNumber, input.TrackingNumber, DbType.String, size: StoreLimits.TrackingNumberMaxLength);
            parameters.Add(Params.StoreOrder.Note, input.Note, DbType.String, size: StoreLimits.DeliveryNoteMaxLength);
            using var payments = StoreSaleRepository.ToPaymentTable([]);
            using var damaged = ToDamagedTable([]);
            parameters.Add(Params.StoreSale.Payments, payments.AsTableValuedParameter(StoredProcedure.StoreSalePaymentType));
            parameters.Add(Params.StoreDelivery.Damaged, damaged.AsTableValuedParameter(StoredProcedure.StoreDeliveryDamagedType));
            var outcome = await dapperHandler.QuerySingleAsync<StoreDeliveryStepOutcomeResult>(StoredProcedure.StoreDeliveryManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Moves a delivery order to Out For Delivery.
        /// </summary>
        /// <remarks>
        /// Purpose: The Out For Delivery button of the delivery order.
        /// Request Flow: IStoreDeliveryService.MarkOutForDeliveryAsync() -> IStoreDeliveryRepository.OutForDeliveryAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure moves a Shipped or Delivery Failed order to Out For Delivery.
        /// Repository Interaction: Runs StoredProcedure.StoreDeliveryManage with ActionId DefaultNumber.Nine through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 when done, or a refusal code.
        /// </remarks>
        /// <param name="input">The order and the note.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreDeliveryStepOutcomeResult> OutForDeliveryAsync(StoreDeliveryStepDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Nine);
            parameters.Add(Params.StoreOrder.OrderId, input.OrderId, DbType.Int64);
            parameters.Add(Params.StoreOrder.Note, input.Note, DbType.String, size: StoreLimits.DeliveryNoteMaxLength);
            using var payments = StoreSaleRepository.ToPaymentTable([]);
            using var damaged = ToDamagedTable([]);
            parameters.Add(Params.StoreSale.Payments, payments.AsTableValuedParameter(StoredProcedure.StoreSalePaymentType));
            parameters.Add(Params.StoreDelivery.Damaged, damaged.AsTableValuedParameter(StoredProcedure.StoreDeliveryDamagedType));
            var outcome = await dapperHandler.QuerySingleAsync<StoreDeliveryStepOutcomeResult>(StoredProcedure.StoreDeliveryManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Records the hand-over of a delivery order and the payment received.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delivered form of the delivery order.
        /// Request Flow: IStoreDeliveryService.MarkDeliveredAsync() -> IStoreDeliveryRepository.DeliveredAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the payments, creates the sale and the receipt once (the delivery fee is a fee line) and moves the order to Delivered in one transaction.
        /// Repository Interaction: Runs StoredProcedure.StoreDeliveryManage with ActionId DefaultNumber.Ten through IDapperHandler.QuerySingleAsync with the payments as a table-valued parameter.
        /// Response Details: The outcome row: 1 and the receipt, or a refusal code.
        /// </remarks>
        /// <param name="input">The order, the payments, the note and the key.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreDeliveryDeliveredOutcomeResult> DeliveredAsync(StoreDeliveryDeliveredDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var payments = StoreSaleRepository.ToPaymentTable(input.Payments);
            using var damaged = ToDamagedTable([]);
            var parameters = Scope(DefaultNumber.Ten);
            parameters.Add(Params.StoreOrder.OrderId, input.OrderId, DbType.Int64);
            parameters.Add(Params.StoreOrder.Note, input.Notes, DbType.String, size: StoreLimits.DeliveryNoteMaxLength);
            parameters.Add(Params.StoreSale.IdempotencyKey, input.IdempotencyKey, DbType.String, size: StoreLimits.IdempotencyKeyMaxLength);
            parameters.Add(Params.StoreSale.Payments, payments.AsTableValuedParameter(StoredProcedure.StoreSalePaymentType));
            parameters.Add(Params.StoreDelivery.Damaged, damaged.AsTableValuedParameter(StoredProcedure.StoreDeliveryDamagedType));
            var outcome = await dapperHandler.QuerySingleAsync<StoreDeliveryDeliveredOutcomeResult>(StoredProcedure.StoreDeliveryManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Records that a delivery failed.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delivery Failed form of the delivery order.
        /// Request Flow: IStoreDeliveryService.MarkDeliveryFailedAsync() -> IStoreDeliveryRepository.FailedAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure moves a Shipped or Out For Delivery order to Delivery Failed and keeps the reason for the staff only.
        /// Repository Interaction: Runs StoredProcedure.StoreDeliveryManage with ActionId DefaultNumber.Eleven through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 when done, or a refusal code.
        /// </remarks>
        /// <param name="input">The order and the reason.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreDeliveryStepOutcomeResult> FailedAsync(StoreDeliveryFailedDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Eleven);
            parameters.Add(Params.StoreOrder.OrderId, input.OrderId, DbType.Int64);
            parameters.Add(Params.StoreSale.Reason, input.Reason, DbType.String, size: StoreLimits.DeliveryNoteMaxLength);
            using var payments = StoreSaleRepository.ToPaymentTable([]);
            using var damaged = ToDamagedTable([]);
            parameters.Add(Params.StoreSale.Payments, payments.AsTableValuedParameter(StoredProcedure.StoreSalePaymentType));
            parameters.Add(Params.StoreDelivery.Damaged, damaged.AsTableValuedParameter(StoredProcedure.StoreDeliveryDamagedType));
            var outcome = await dapperHandler.QuerySingleAsync<StoreDeliveryStepOutcomeResult>(StoredProcedure.StoreDeliveryManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Returns a delivery order to the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Return To Parish form of the delivery order.
        /// Request Flow: IStoreDeliveryService.ReturnDeliveryToParishAsync() -> IStoreDeliveryRepository.ReturnAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure puts the quantities back in stock (Delivery Return) except for the damaged items and moves the order to Returned To Parish in one transaction.
        /// Repository Interaction: Runs StoredProcedure.StoreDeliveryManage with ActionId DefaultNumber.Twelve through IDapperHandler.QuerySingleAsync with the damaged items as a table-valued parameter.
        /// Response Details: The outcome row: 1, the units put back and the damaged units, or a refusal code.
        /// </remarks>
        /// <param name="input">The order, the damaged items and the note.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreDeliveryReturnOutcomeResult> ReturnAsync(StoreDeliveryReturnDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var payments = StoreSaleRepository.ToPaymentTable([]);
            using var damaged = ToDamagedTable(input.DamagedItemIds);
            var parameters = Scope(DefaultNumber.Twelve);
            parameters.Add(Params.StoreOrder.OrderId, input.OrderId, DbType.Int64);
            parameters.Add(Params.StoreOrder.Note, input.Note, DbType.String, size: StoreLimits.DeliveryNoteMaxLength);
            parameters.Add(Params.StoreSale.Payments, payments.AsTableValuedParameter(StoredProcedure.StoreSalePaymentType));
            parameters.Add(Params.StoreDelivery.Damaged, damaged.AsTableValuedParameter(StoredProcedure.StoreDeliveryDamagedType));
            var outcome = await dapperHandler.QuerySingleAsync<StoreDeliveryReturnOutcomeResult>(StoredProcedure.StoreDeliveryManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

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
        /// Repository Interaction: Runs StoredProcedure.StoreDeliveryManage with ActionId DefaultNumber.Four through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 when done, or a refusal code.
        /// </remarks>
        /// <param name="input">The zone identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreDeliveryZoneOutcomeResult> DeleteZoneAsync(StoreDeliveryZoneIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.StoreDelivery.ZoneId, input.ZoneId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<StoreDeliveryZoneOutcomeResult>(StoredProcedure.StoreDeliveryManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the parish and the user of the token.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Builds the table of the damaged items of a return to the parish.
        /// </summary>
        /// <param name="itemIds">The damaged items.</param>
        /// <returns>The table to pass as StoredProcedure.StoreDeliveryDamagedType.</returns>
        public static DataTable ToDamagedTable(IEnumerable<int> itemIds)
        {
            ArgumentNullException.ThrowIfNull(itemIds);
            var table = new DataTable();
            table.Columns.Add(Params.StoreDelivery.DamagedItemColumn, typeof(int));
            foreach (int itemId in itemIds)
            {
                table.Rows.Add(itemId);
            }

            return table;
        }

        #endregion Helpers
    }
}
