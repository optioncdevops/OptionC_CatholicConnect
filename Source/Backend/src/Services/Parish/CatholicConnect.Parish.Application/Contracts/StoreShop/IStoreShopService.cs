namespace CatholicConnect.Parish.Application.Contracts.StoreShop
{
    /// <summary>
    /// Business-logic contract of the member shopping of the Virtual Store (feature 124) for the Parish microservice: the shop options, the cart, placing an order, and the orders,
    /// receipts and returns of the signed-in member. The member is the signed-in user's own profile, never a value of the request.
    /// </summary>
    public interface IStoreShopService
    {
        #region GET Methods

        /// <summary>
        /// Returns the shop options of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: Decide what the shop pages show.
        /// Request Flow: StoreShopController.GetShopOptions() -> IStoreShopService.GetShopOptionsAsync() -> IStoreShopRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IStoreShopRepository.GetOptionsAsync().
        /// Response Details: Success with the options; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the options.</returns>
        Task<ResultArgs> GetShopOptionsAsync();

        /// <summary>
        /// Returns the cart of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Cart tab.
        /// Request Flow: StoreShopController.GetCart() -> IStoreShopService.GetCartAsync() -> IStoreShopRepository.GetCartAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IStoreShopRepository.GetCartAsync().
        /// Response Details: Success with the lines and the totals; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the cart.</returns>
        Task<ResultArgs> GetCartAsync();

        /// <summary>
        /// Returns one page of the orders of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Orders tab.
        /// Request Flow: StoreShopController.GetMyOrders() -> IStoreShopService.GetMyOrdersAsync() -> IStoreShopRepository.GetMyOrdersAsync().
        /// Validation Details: StoreMyOrderQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; the procedure returns only the member's own orders.
        /// Repository Interaction: Calls IStoreShopRepository.GetMyOrdersAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the status filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMyOrdersAsync(StoreMyOrderQueryDTO query);

        /// <summary>
        /// Returns one order of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The order details of the My Orders tab.
        /// Request Flow: StoreShopController.GetMyOrder() -> IStoreShopService.GetMyOrderAsync() -> IStoreShopRepository.GetMyOrderAsync().
        /// Validation Details: StoreOrderIdDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The order only when it is the member's own; another member's order is not found.
        /// Repository Interaction: Calls IStoreShopRepository.GetMyOrderAsync().
        /// Response Details: Success with the order; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order identifier.</param>
        /// <returns>ResultArgs containing the order.</returns>
        Task<ResultArgs> GetMyOrderAsync(StoreOrderIdDTO input);

        /// <summary>
        /// Returns one page of the receipts of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Receipts tab.
        /// Request Flow: StoreShopController.GetMyReceipts() -> IStoreShopService.GetMyReceiptsAsync() -> IStoreShopRepository.GetMyReceiptsAsync().
        /// Validation Details: StoreMyReceiptQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; the procedure returns only the sales of which the member is the buyer.
        /// Repository Interaction: Calls IStoreShopRepository.GetMyReceiptsAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMyReceiptsAsync(StoreMyReceiptQueryDTO query);

        /// <summary>
        /// Returns one receipt of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The receipt view and print of the My Receipts tab.
        /// Request Flow: StoreShopController.GetMyReceipt() -> IStoreShopService.GetMyReceiptAsync() -> IStoreShopRepository.GetMyReceiptAsync().
        /// Validation Details: StoreSaleLookupDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The sale only when its buyer is the member; another member's sale is not found.
        /// Repository Interaction: Calls IStoreShopRepository.GetMyReceiptAsync().
        /// Response Details: Success with the sale; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="lookup">The sale identifier or the receipt number.</param>
        /// <returns>ResultArgs containing the sale.</returns>
        Task<ResultArgs> GetMyReceiptAsync(StoreSaleLookupDTO lookup);

        /// <summary>
        /// Returns one page of the returns of the sales of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Returns tab.
        /// Request Flow: StoreShopController.GetMyReturns() -> IStoreShopService.GetMyReturnsAsync() -> IStoreShopRepository.GetMyReturnsAsync().
        /// Validation Details: StoreMyReturnQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; the procedure returns only the returns of the member's own sales.
        /// Repository Interaction: Calls IStoreShopRepository.GetMyReturnsAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMyReturnsAsync(StoreMyReturnQueryDTO query);

        /// <summary>
        /// Returns the delivery fee of the cart of the signed-in member for a ZIP code.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the delivery fee and the total in My Cart before the order is placed.
        /// Request Flow: StoreShopController.GetDeliveryFee() -> IStoreShopService.GetDeliveryFeeAsync() -> IStoreShopRepository.GetDeliveryFeeAsync().
        /// Validation Details: StoreDeliveryFeeQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure finds the zone by the longest ZIP prefix and refuses when delivery or payment on delivery is not available, the cart is empty or no zone covers the ZIP code.
        /// Repository Interaction: Calls IStoreShopRepository.GetDeliveryFeeAsync().
        /// Response Details: Success with the fee; UnAuthorized; UnprocessableEntity (ordering or delivery off, no member profile, cart, payment on delivery, ZIP code or no zone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The ZIP code.</param>
        /// <returns>ResultArgs containing the fee.</returns>
        Task<ResultArgs> GetDeliveryFeeAsync(StoreDeliveryFeeQueryDTO query);

        /// <summary>
        /// Returns the delivery zones the signed-in member can order to.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the zones, their ZIP prefixes and fees in My Cart.
        /// Request Flow: StoreShopController.GetDeliveryZones() -> IStoreShopService.GetDeliveryZonesAsync() -> IStoreShopRepository.GetDeliveryZonesAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None; the procedure answers no zone while delivery is not available.
        /// Repository Interaction: Calls IStoreShopRepository.GetDeliveryZonesAsync().
        /// Response Details: Success with the zones; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the zones.</returns>
        Task<ResultArgs> GetDeliveryZonesAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds, changes or removes one cart line of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add To Cart button and the quantity editor of the cart.
        /// Request Flow: StoreShopController.SaveCartLine() -> IStoreShopService.SaveCartLineAsync() -> IStoreShopRepository.SaveCartLineAsync().
        /// Validation Details: StoreCartLineDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure refuses while ordering is off or when the user has no member profile, sets the quantity and removes the line at 0; maps the outcome to a catalog message.
        /// Repository Interaction: Calls IStoreShopRepository.SaveCartLineAsync().
        /// Response Details: Success with "Cart Updated Successfully." and the number of cart lines; UnAuthorized; NotFound; UnprocessableEntity (ordering off, no member profile, item or quantity); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The item and the quantity.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveCartLineAsync(StoreCartLineDTO input);

        /// <summary>
        /// Empties the cart of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Clear Cart button.
        /// Request Flow: StoreShopController.ClearCart() -> IStoreShopService.ClearCartAsync() -> IStoreShopRepository.ClearCartAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The procedure refuses while ordering is off or when the user has no member profile.
        /// Repository Interaction: Calls IStoreShopRepository.ClearCartAsync().
        /// Response Details: Success with "Cart Cleared Successfully."; UnAuthorized; UnprocessableEntity (ordering off or no member profile); InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ClearCartAsync();

        /// <summary>
        /// Places an order from the cart and reserves the stock.
        /// </summary>
        /// <remarks>
        /// Purpose: The Place Order button of the cart.
        /// Request Flow: StoreShopController.PlaceOrder() -> IStoreShopService.PlaceOrderAsync() -> IStoreShopRepository.PlaceOrderAsync().
        /// Validation Details: StoreOrderPlaceDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure checks the items, the available stock and the limits and reserves the stock in one transaction; a refusal about one item keeps the outcome as data so the screen can mark it.
        /// Repository Interaction: Calls IStoreShopRepository.PlaceOrderAsync().
        /// Response Details: Created with "Order Placed Successfully." and the order; UnAuthorized; Conflict (key reused); UnprocessableEntity (ordering off, no profile, cart, stock, item or limit); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The note and the key.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> PlaceOrderAsync(StoreOrderPlaceDTO input);

        /// <summary>
        /// Cancels an order of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel Order button of My Orders.
        /// Request Flow: StoreShopController.CancelMyOrder() -> IStoreShopService.CancelMyOrderAsync() -> IStoreShopRepository.CancelMyOrderAsync().
        /// Validation Details: StoreMyOrderCancelDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure cancels only an own order that is New or Confirmed and releases its reservations; cancelling is allowed while ordering is off, because it only frees stock.
        /// Repository Interaction: Calls IStoreShopRepository.CancelMyOrderAsync().
        /// Response Details: Success with "Order Cancelled Successfully."; UnAuthorized; NotFound; Conflict (the order cannot be cancelled any more); UnprocessableEntity (no member profile); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> CancelMyOrderAsync(StoreMyOrderCancelDTO input);

        #endregion POST Methods
    }
}
