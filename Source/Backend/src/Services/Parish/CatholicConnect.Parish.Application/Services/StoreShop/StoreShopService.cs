namespace CatholicConnect.Parish.Application.Services.StoreShop
{
    /// <summary>
    /// Business-logic implementation of IStoreShopService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the member shopping of the Virtual Store (feature 124): reads the shop options, the cart and the orders, receipts and returns of the
    ///   signed-in member, changes the cart, places and cancels an order through the shop procedure, maps the typed procedure outcomes to catalog messages and explicit status
    ///   codes (StoreOrderService.MapRefusal) and logs failures; the parish and the user are the token's and the member is found from the user in SQL.
    /// </summary>
    public class StoreShopService(IStoreShopRepository repository, IStoreRefundService refunds, UserContextData userContext, ILogger<StoreShopService> logger): IStoreShopService
    {
        #region GET Methods

        /// <summary>
        /// Returns the shop options of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: Decide what the shop pages show.
        /// Request Flow: StoreShopController.GetShopOptions() -> StoreShopService.GetShopOptionsAsync() -> IStoreShopRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IStoreShopRepository.GetOptionsAsync().
        /// Response Details: Success with the options; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the options.</returns>
        public async Task<ResultArgs> GetShopOptionsAsync()
        {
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
                    result.ResultData = await repository.GetOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreShopFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the cart of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Cart tab.
        /// Request Flow: StoreShopController.GetCart() -> StoreShopService.GetCartAsync() -> IStoreShopRepository.GetCartAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IStoreShopRepository.GetCartAsync().
        /// Response Details: Success with the lines and the totals; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the cart.</returns>
        public async Task<ResultArgs> GetCartAsync()
        {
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
                    result.ResultData = await repository.GetCartAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreShopFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the orders of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Orders tab.
        /// Request Flow: StoreShopController.GetMyOrders() -> StoreShopService.GetMyOrdersAsync() -> IStoreShopRepository.GetMyOrdersAsync().
        /// Validation Details: StoreMyOrderQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; the procedure returns only the member's own orders.
        /// Repository Interaction: Calls IStoreShopRepository.GetMyOrdersAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the status filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMyOrdersAsync(StoreMyOrderQueryDTO query)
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
                    result.ResultData = await repository.GetMyOrdersAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreShopFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one order of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The order details of the My Orders tab.
        /// Request Flow: StoreShopController.GetMyOrder() -> StoreShopService.GetMyOrderAsync() -> IStoreShopRepository.GetMyOrderAsync().
        /// Validation Details: StoreOrderIdDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The order only when it is the member's own; another member's order is not found.
        /// Repository Interaction: Calls IStoreShopRepository.GetMyOrderAsync().
        /// Response Details: Success with the order; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order identifier.</param>
        /// <returns>ResultArgs containing the order.</returns>
        public async Task<ResultArgs> GetMyOrderAsync(StoreOrderIdDTO input)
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
                    var order = await repository.GetMyOrderAsync(input);
                    (result.StatusCode, result.StatusMessage) = order is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                    result.ResultData = order;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreShopFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the receipts of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Receipts tab.
        /// Request Flow: StoreShopController.GetMyReceipts() -> StoreShopService.GetMyReceiptsAsync() -> IStoreShopRepository.GetMyReceiptsAsync().
        /// Validation Details: StoreMyReceiptQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; the procedure returns only the sales of which the member is the buyer.
        /// Repository Interaction: Calls IStoreShopRepository.GetMyReceiptsAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMyReceiptsAsync(StoreMyReceiptQueryDTO query)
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
                    result.ResultData = await repository.GetMyReceiptsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreShopFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one receipt of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The receipt view and print of the My Receipts tab.
        /// Request Flow: StoreShopController.GetMyReceipt() -> StoreShopService.GetMyReceiptAsync() -> IStoreShopRepository.GetMyReceiptAsync().
        /// Validation Details: StoreSaleLookupDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The sale only when its buyer is the member; another member's sale is not found.
        /// Repository Interaction: Calls IStoreShopRepository.GetMyReceiptAsync().
        /// Response Details: Success with the sale; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="lookup">The sale identifier or the receipt number.</param>
        /// <returns>ResultArgs containing the sale.</returns>
        public async Task<ResultArgs> GetMyReceiptAsync(StoreSaleLookupDTO lookup)
        {
            ArgumentNullException.ThrowIfNull(lookup);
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
                    var sale = await repository.GetMyReceiptAsync(lookup);
                    (result.StatusCode, result.StatusMessage) = sale is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                    result.ResultData = sale;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreShopFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the returns of the sales of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Returns tab.
        /// Request Flow: StoreShopController.GetMyReturns() -> StoreShopService.GetMyReturnsAsync() -> IStoreShopRepository.GetMyReturnsAsync().
        /// Validation Details: StoreMyReturnQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; the procedure returns only the returns of the member's own sales.
        /// Repository Interaction: Calls IStoreShopRepository.GetMyReturnsAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMyReturnsAsync(StoreMyReturnQueryDTO query)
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
                    result.ResultData = await repository.GetMyReturnsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreShopFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the delivery fee of the cart of the signed-in member for a ZIP code.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the delivery fee and the total in My Cart before the order is placed.
        /// Request Flow: StoreShopController.GetDeliveryFee() -> StoreShopService.GetDeliveryFeeAsync() -> IStoreShopRepository.GetDeliveryFeeAsync().
        /// Validation Details: StoreDeliveryFeeQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure finds the zone by the longest ZIP prefix and refuses when delivery or payment on delivery is not available, the cart is empty or no zone covers the ZIP code. The ZIP code is not logged.
        /// Repository Interaction: Calls IStoreShopRepository.GetDeliveryFeeAsync().
        /// Response Details: Success with the fee; UnAuthorized; UnprocessableEntity (ordering or delivery off, no member profile, cart, payment on delivery, ZIP code or no zone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The ZIP code.</param>
        /// <returns>ResultArgs containing the fee.</returns>
        public async Task<ResultArgs> GetDeliveryFeeAsync(StoreDeliveryFeeQueryDTO query)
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
                    var fee = await repository.GetDeliveryFeeAsync(query);
                    (result.StatusCode, result.StatusMessage) = fee.Result == (int)StoreSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully) : StoreDeliveryService.MapRefusal(fee.Result);
                    result.ResultData = fee.Result == (int)StoreSaveStatus.Done ? fee : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreShopFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the delivery zones the signed-in member can order to.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the zones, their ZIP prefixes and fees in My Cart.
        /// Request Flow: StoreShopController.GetDeliveryZones() -> StoreShopService.GetDeliveryZonesAsync() -> IStoreShopRepository.GetDeliveryZonesAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None; the procedure answers no zone while delivery is not available.
        /// Repository Interaction: Calls IStoreShopRepository.GetDeliveryZonesAsync().
        /// Response Details: Success with the zones; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the zones.</returns>
        public async Task<ResultArgs> GetDeliveryZonesAsync()
        {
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
                    result.ResultData = await repository.GetDeliveryZonesAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreShopFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds, changes or removes one cart line of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add To Cart button and the quantity editor of the cart.
        /// Request Flow: StoreShopController.SaveCartLine() -> StoreShopService.SaveCartLineAsync() -> IStoreShopRepository.SaveCartLineAsync().
        /// Validation Details: StoreCartLineDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure refuses while ordering is off or when the user has no member profile, sets the quantity and removes the line at 0; maps the outcome to a catalog message.
        /// Repository Interaction: Calls IStoreShopRepository.SaveCartLineAsync().
        /// Response Details: Success with "Cart Updated Successfully." and the number of cart lines; UnAuthorized; NotFound; UnprocessableEntity (ordering off, no member profile, item or quantity); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The item and the quantity.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveCartLineAsync(StoreCartLineDTO input)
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
                    var outcome = await repository.SaveCartLineAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome.Result == (int)StoreSaveStatus.Done ? (ErrorCodes.Success, ParishMessages.StoreCartUpdated) : StoreOrderService.MapRefusal(outcome.Result);
                    result.ResultData = outcome.Result == (int)StoreSaveStatus.Done ? outcome : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreShopFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Empties the cart of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Clear Cart button.
        /// Request Flow: StoreShopController.ClearCart() -> StoreShopService.ClearCartAsync() -> IStoreShopRepository.ClearCartAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The procedure refuses while ordering is off or when the user has no member profile.
        /// Repository Interaction: Calls IStoreShopRepository.ClearCartAsync().
        /// Response Details: Success with "Cart Cleared Successfully."; UnAuthorized; UnprocessableEntity (ordering off or no member profile); InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ClearCartAsync()
        {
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
                    var outcome = await repository.ClearCartAsync();
                    (result.StatusCode, result.StatusMessage) = outcome.Result == (int)StoreSaveStatus.Done ? (ErrorCodes.Success, ParishMessages.StoreCartCleared) : StoreOrderService.MapRefusal(outcome.Result);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreShopFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Places an order from the cart and reserves the stock.
        /// </summary>
        /// <remarks>
        /// Purpose: The Place Order button of the cart.
        /// Request Flow: StoreShopController.PlaceOrder() -> StoreShopService.PlaceOrderAsync() -> IStoreShopRepository.PlaceOrderAsync().
        /// Validation Details: StoreOrderPlaceDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure checks the items, the available stock and the limits and reserves the stock in one transaction; a refusal about one item keeps the outcome as data so the screen can mark it.
        /// Repository Interaction: Calls IStoreShopRepository.PlaceOrderAsync().
        /// Response Details: Created with "Order Placed Successfully." and the order; UnAuthorized; Conflict (key reused); UnprocessableEntity (ordering or delivery off, payment on delivery, address, no zone for the ZIP code, no profile, cart, stock, item or limit); InternalServerError (logged). The delivery address is never logged.
        /// </remarks>
        /// <param name="input">The note and the key.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> PlaceOrderAsync(StoreOrderPlaceDTO input)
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
                    var outcome = await repository.PlaceOrderAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome.Result == (int)StoreSaveStatus.Done ? (ErrorCodes.Created, ParishMessages.StoreOrderPlaced) : StoreDeliveryService.MapRefusal(outcome.Result);
                    result.ResultData = outcome.Result == (int)StoreSaveStatus.Done || outcome.FailedItemId is not null ? outcome : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreShopFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Cancels an order of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel Order button of My Orders.
        /// Request Flow: StoreShopController.CancelMyOrder() -> StoreShopService.CancelMyOrderAsync() -> IStoreShopRepository.CancelMyOrderAsync().
        /// Validation Details: StoreMyOrderCancelDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure cancels only an own order that is New or Confirmed and releases its reservations; cancelling is allowed while ordering is off, because it only frees stock.
        /// Repository Interaction: Calls IStoreShopRepository.CancelMyOrderAsync().
        /// Response Details: Success with "Order Cancelled Successfully."; UnAuthorized; NotFound; Conflict (the order cannot be cancelled any more); UnprocessableEntity (no member profile); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CancelMyOrderAsync(StoreMyOrderCancelDTO input)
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
                    var outcome = await repository.CancelMyOrderAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome.Result == (int)StoreSaveStatus.Done ? (ErrorCodes.Success, ParishMessages.StoreOrderCancelled) : StoreOrderService.MapRefusal(outcome.Result);
                    if (outcome.Result == (int)StoreSaveStatus.Done)
                    {
                        _ = await refunds.SendRefundsAsync(new StorePaymentRefundLookupDTO { OrderId = input.OrderId });
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreShopFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
