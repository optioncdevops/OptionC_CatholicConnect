namespace CatholicConnect.Parish.Application.Services.StoreDelivery
{
    /// <summary>
    /// Business-logic implementation of IStoreDeliveryService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the delivery of the Virtual Store (feature 125): reads and saves the delivery zones, reads the delivery queue and one delivery, and moves a
    ///   delivery order through pack, ship, out for delivery, delivered (the payment and the receipt), delivery failed and return to the parish; maps the typed procedure outcomes to
    ///   catalog messages and explicit status codes (MapRefusal) and logs failures; the parish and the user are the token's. The delivery address and the phone number are personal
    ///   data: they are never written to a log or to an exception text.
    /// </summary>
    public class StoreDeliveryService(IStoreDeliveryRepository repository, IStoreOrderRepository orderRepository, UserContextData userContext, ILogger<StoreDeliveryService> logger): IStoreDeliveryService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the delivery zones.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delivery Zones sub-tab.
        /// Request Flow: StoreDeliveryController.GetDeliveryZones() -> StoreDeliveryService.GetDeliveryZonesAsync() -> IStoreDeliveryRepository.GetZonesAsync().
        /// Validation Details: StoreDeliveryZoneQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IStoreDeliveryRepository.GetZonesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the active filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetDeliveryZonesAsync(StoreDeliveryZoneQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetZonesAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreDeliveryFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one delivery zone.
        /// </summary>
        /// <remarks>
        /// Purpose: The zone form.
        /// Request Flow: StoreDeliveryController.GetDeliveryZone() -> StoreDeliveryService.GetDeliveryZoneAsync() -> IStoreDeliveryRepository.GetZoneAsync().
        /// Validation Details: StoreDeliveryZoneIdDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The zone of the signed-in parish only.
        /// Repository Interaction: Calls IStoreDeliveryRepository.GetZoneAsync().
        /// Response Details: Success with the zone; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The zone identifier.</param>
        /// <returns>ResultArgs containing the zone.</returns>
        public async Task<ResultArgs> GetDeliveryZoneAsync(StoreDeliveryZoneIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var zone = await repository.GetZoneAsync(input);
                    (result.StatusCode, result.StatusMessage) = zone is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                    result.ResultData = zone;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreDeliveryFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the delivery queue with its cards.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delivery Queue sub-tab.
        /// Request Flow: StoreDeliveryController.GetDeliveries() -> StoreDeliveryService.GetDeliveriesAsync() -> IStoreDeliveryRepository.GetDeliveriesAsync().
        /// Validation Details: StoreDeliveryQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; the rows show the city and ZIP code only.
        /// Repository Interaction: Calls IStoreDeliveryRepository.GetDeliveriesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page with the cards; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the page and the cards.</returns>
        public async Task<ResultArgs> GetDeliveriesAsync(StoreDeliveryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetDeliveriesAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreDeliveryFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one delivery order with its address, lines and history.
        /// </summary>
        /// <remarks>
        /// Purpose: The detail dialog of the delivery queue.
        /// Request Flow: StoreDeliveryController.GetDelivery() -> StoreDeliveryService.GetDeliveryAsync() -> IStoreDeliveryRepository.GetDeliveryAsync().
        /// Validation Details: StoreOrderIdDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The delivery order of the signed-in parish only; a pickup order or another parish's order is not found. The address is never logged.
        /// Repository Interaction: Calls IStoreDeliveryRepository.GetDeliveryAsync().
        /// Response Details: Success with the delivery; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order identifier.</param>
        /// <returns>ResultArgs containing the delivery.</returns>
        public async Task<ResultArgs> GetDeliveryAsync(StoreOrderIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var delivery = await repository.GetDeliveryAsync(input);
                    (result.StatusCode, result.StatusMessage) = delivery is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                    result.ResultData = delivery;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreDeliveryFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the delivery report: the totals, the figures by zone and by carrier.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delivery Report sub-tab.
        /// Request Flow: StoreDeliveryController.GetDeliveryReport() -> StoreDeliveryService.GetDeliveryReportAsync() -> IStoreDeliveryRepository.GetReportAsync().
        /// Validation Details: StoreDeliveryReportQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the days on as given; the procedure defaults and limits them.
        /// Repository Interaction: Calls IStoreDeliveryRepository.GetReportAsync().
        /// Response Details: Success with the report; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The days.</param>
        /// <returns>ResultArgs containing the report.</returns>
        public async Task<ResultArgs> GetDeliveryReportAsync(StoreDeliveryReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetReportAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreDeliveryFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes a delivery zone.
        /// </summary>
        /// <remarks>
        /// Purpose: The save of the zone form.
        /// Request Flow: StoreDeliveryController.SaveDeliveryZone() -> StoreDeliveryService.SaveDeliveryZoneAsync() -> IStoreDeliveryRepository.SaveZoneAsync().
        /// Validation Details: StoreDeliveryZoneSaveDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure checks the prefixes and the name; a refusal about a prefix keeps the outcome as data so the screen can show the conflicting zone.
        /// Repository Interaction: Calls IStoreDeliveryRepository.SaveZoneAsync().
        /// Response Details: Created with "Saved Successfully." for a new zone, Success with "Updated Successfully." for a change; UnAuthorized; NotFound; Conflict (name or prefix in use); UnprocessableEntity (a value out of range); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The zone.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveDeliveryZoneAsync(StoreDeliveryZoneSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = await repository.SaveZoneAsync(input);
                    bool done = outcome.Result == (int)StoreSaveStatus.Done;
                    (result.StatusCode, result.StatusMessage) = done
                        ? (input.ZoneId is null ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully))
                        : MapRefusal(outcome.Result);
                    result.ResultData = done || outcome.ConflictZoneId is not null ? outcome : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreDeliveryFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Moves a delivery order to Packed.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pack button of the delivery order.
        /// Request Flow: StoreDeliveryController.PackDelivery() -> StoreDeliveryService.PackDeliveryAsync() -> IStoreDeliveryRepository.PackAsync().
        /// Validation Details: StoreDeliveryStepDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure moves a New or Confirmed delivery order to Packed.
        /// Repository Interaction: Calls IStoreDeliveryRepository.PackAsync().
        /// Response Details: Success with "Delivery Order Packed Successfully."; UnAuthorized; NotFound; Conflict (the move is not valid, the order is closed or it is a pickup order); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order and the note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> PackDeliveryAsync(StoreDeliveryStepDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = await repository.PackAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome.Result == (int)StoreSaveStatus.Done ? (ErrorCodes.Success, ParishMessages.StoreDeliveryPacked) : MapRefusal(outcome.Result);
                    result.ResultData = outcome.Result == (int)StoreSaveStatus.Done ? outcome : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreDeliveryFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Ships a delivery order with its carrier and tracking number.
        /// </summary>
        /// <remarks>
        /// Purpose: The Ship button of the delivery order.
        /// Request Flow: StoreDeliveryController.ShipDelivery() -> StoreDeliveryService.ShipDeliveryAsync() -> IStoreDeliveryRepository.ShipAsync().
        /// Validation Details: StoreDeliveryShipDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure deducts the stock and moves the order to Shipped; a stock refusal keeps the item as data; the member gets a notification (a failure to write it is logged and never changes the answer).
        /// Repository Interaction: Calls IStoreDeliveryRepository.ShipAsync() and IStoreOrderRepository.NotifyAsync().
        /// Response Details: Success with "Delivery Order Shipped Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity (a value out of range or not enough physical stock); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order, the carrier, the tracking number and the note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ShipDeliveryAsync(StoreDeliveryShipDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = await repository.ShipAsync(input);
                    bool done = outcome.Result == (int)StoreSaveStatus.Done;
                    (result.StatusCode, result.StatusMessage) = done ? (ErrorCodes.Success, ParishMessages.StoreDeliveryShipped) : MapRefusal(outcome.Result);
                    result.ResultData = done || outcome.FailedItemId is not null ? outcome : null;
                    if (done && outcome.MemberUserId is not null)
                    {
                        try
                        {
                            _ = await orderRepository.NotifyAsync(
                            [
                                new StoreOrderNotificationDTO
                                {
                                    ParishId = userContext.ParishId,
                                    ToUserId = outcome.MemberUserId.Value,
                                    FromUserId = userContext.UserId,
                                    Title = ParishNotificationContents.StoreOrderShippedTitle,
                                    Content = string.Format(CultureInfo.InvariantCulture, ParishNotificationContents.StoreOrderShippedText, outcome.OrderNumber),
                                    LinkPath = StoreLimits.OrderNotificationLink
                                }
                            ]);
                        }
                        catch (Exception ex)
                        {
                            AppLogger.LogWarning(logger, ex, ParishLogMessages.StoreOrderNotifyFailed, (int)DefaultNumber.One);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreDeliveryFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Moves a delivery order to Out For Delivery.
        /// </summary>
        /// <remarks>
        /// Purpose: The Out For Delivery button of the delivery order.
        /// Request Flow: StoreDeliveryController.MarkOutForDelivery() -> StoreDeliveryService.MarkOutForDeliveryAsync() -> IStoreDeliveryRepository.OutForDeliveryAsync().
        /// Validation Details: StoreDeliveryStepDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure moves a Shipped or Delivery Failed order to Out For Delivery.
        /// Repository Interaction: Calls IStoreDeliveryRepository.OutForDeliveryAsync().
        /// Response Details: Success with "Delivery Order Is Out For Delivery."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order and the note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> MarkOutForDeliveryAsync(StoreDeliveryStepDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = await repository.OutForDeliveryAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome.Result == (int)StoreSaveStatus.Done ? (ErrorCodes.Success, ParishMessages.StoreDeliveryOutForDelivery) : MapRefusal(outcome.Result);
                    result.ResultData = outcome.Result == (int)StoreSaveStatus.Done ? outcome : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreDeliveryFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Records the hand-over of a delivery order and the payment received.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delivered form of the delivery order.
        /// Request Flow: StoreDeliveryController.MarkDelivered() -> StoreDeliveryService.MarkDeliveredAsync() -> IStoreDeliveryRepository.DeliveredAsync().
        /// Validation Details: StoreDeliveryDeliveredDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure checks the payments, creates the sale and the receipt once and moves the order to Delivered; a repeated key answers the first receipt; the member gets a notification (a failure to write it is logged and never changes the answer).
        /// Repository Interaction: Calls IStoreDeliveryRepository.DeliveredAsync() and IStoreOrderRepository.NotifyAsync().
        /// Response Details: Created with "Delivery Order Delivered Successfully." and the receipt; UnAuthorized; NotFound; Conflict (key reused, move not valid, order closed); UnprocessableEntity (payment); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order, the payments, the note and the key.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> MarkDeliveredAsync(StoreDeliveryDeliveredDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = await repository.DeliveredAsync(input);
                    bool done = outcome.Result == (int)StoreSaveStatus.Done;
                    (result.StatusCode, result.StatusMessage) = done ? (ErrorCodes.Created, ParishMessages.StoreDeliveryDelivered) : MapRefusal(outcome.Result);
                    result.ResultData = done ? outcome : null;
                    if (done && !outcome.Replayed && outcome.MemberUserId is not null)
                    {
                        try
                        {
                            _ = await orderRepository.NotifyAsync(
                            [
                                new StoreOrderNotificationDTO
                                {
                                    ParishId = userContext.ParishId,
                                    ToUserId = outcome.MemberUserId.Value,
                                    FromUserId = userContext.UserId,
                                    Title = ParishNotificationContents.StoreOrderDeliveredTitle,
                                    Content = string.Format(CultureInfo.InvariantCulture, ParishNotificationContents.StoreOrderDeliveredText, outcome.OrderNumber),
                                    LinkPath = StoreLimits.OrderNotificationLink
                                }
                            ]);
                        }
                        catch (Exception ex)
                        {
                            AppLogger.LogWarning(logger, ex, ParishLogMessages.StoreOrderNotifyFailed, (int)DefaultNumber.One);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreDeliveryFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Records that a delivery failed.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delivery Failed form of the delivery order.
        /// Request Flow: StoreDeliveryController.MarkDeliveryFailed() -> StoreDeliveryService.MarkDeliveryFailedAsync() -> IStoreDeliveryRepository.FailedAsync().
        /// Validation Details: StoreDeliveryFailedDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure moves a Shipped or Out For Delivery order to Delivery Failed; the reason is for the staff only.
        /// Repository Interaction: Calls IStoreDeliveryRepository.FailedAsync().
        /// Response Details: Success with "Delivery Failure Recorded Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity (reason); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> MarkDeliveryFailedAsync(StoreDeliveryFailedDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = await repository.FailedAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome.Result == (int)StoreSaveStatus.Done ? (ErrorCodes.Success, ParishMessages.StoreDeliveryFailed) : MapRefusal(outcome.Result);
                    result.ResultData = outcome.Result == (int)StoreSaveStatus.Done ? outcome : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreDeliveryFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns a delivery order to the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Return To Parish form of the delivery order.
        /// Request Flow: StoreDeliveryController.ReturnDeliveryToParish() -> StoreDeliveryService.ReturnDeliveryToParishAsync() -> IStoreDeliveryRepository.ReturnAsync().
        /// Validation Details: StoreDeliveryReturnDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure puts the quantities back in stock except for the damaged items and moves the order to Returned To Parish.
        /// Repository Interaction: Calls IStoreDeliveryRepository.ReturnAsync().
        /// Response Details: Success with "Delivery Order Returned To The Parish Successfully." and the units; UnAuthorized; NotFound; Conflict; UnprocessableEntity (note or damaged item); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order, the damaged items and the note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ReturnDeliveryToParishAsync(StoreDeliveryReturnDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = await repository.ReturnAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome.Result == (int)StoreSaveStatus.Done ? (ErrorCodes.Success, ParishMessages.StoreDeliveryReturned) : MapRefusal(outcome.Result);
                    result.ResultData = outcome.Result == (int)StoreSaveStatus.Done ? outcome : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreDeliveryFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a delivery zone.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete button of the zones list.
        /// Request Flow: StoreDeliveryController.DeleteDeliveryZone() -> StoreDeliveryService.DeleteDeliveryZoneAsync() -> IStoreDeliveryRepository.DeleteZoneAsync().
        /// Validation Details: StoreDeliveryZoneIdDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure refuses while an open delivery order uses the zone.
        /// Repository Interaction: Calls IStoreDeliveryRepository.DeleteZoneAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict (the zone is in use); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The zone identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteDeliveryZoneAsync(StoreDeliveryZoneIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = await repository.DeleteZoneAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome.Result == (int)StoreSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(outcome.Result);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreDeliveryFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of Parish.usp_StoreDelivery_Manage to its status code and catalog message: a value out of range (-11) is a delivery value; the other codes go to
        /// StoreOrderService.MapRefusal.
        /// </summary>
        /// <param name="result">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(int result)
        {
            return result == (int)StoreSaveStatus.QuantityInvalid ? (ErrorCodes.UnprocessableEntity, ParishMessages.StoreDeliveryValuesInvalid) : StoreOrderService.MapRefusal(result);
        }

        #endregion Helpers
    }
}
