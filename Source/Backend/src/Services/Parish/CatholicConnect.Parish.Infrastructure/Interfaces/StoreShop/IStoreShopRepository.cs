namespace CatholicConnect.Parish.Infrastructure.Interfaces.StoreShop
{
    /// <summary>
    /// Data-access contract of the member shopping of the Virtual Store (feature 124) for the Parish microservice: the shop options, the cart, placing an order, the orders, receipts
    /// and returns of the signed-in member. The member is found from the signed-in user in SQL, never from the request.
    /// </summary>
    public interface IStoreShopRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the shop options of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: Decide what the shop pages show: ordering on or off, the member profile, the hold time, the limits, the tax and the number of cart lines.
        /// Request Flow: IStoreShopService.GetShopOptionsAsync() -> IStoreShopRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Reads the order settings of the parish and the member linked to the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.StoreShopManage with ActionId DefaultNumber.One.
        /// Response Details: The options.
        /// </remarks>
        /// <returns>The options.</returns>
        Task<StoreShopOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Reads the cart of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the My Cart tab.
        /// Request Flow: IStoreShopService.GetCartAsync() -> IStoreShopRepository.GetCartAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The lines with the current price and available stock, the problem of each line and the totals with the tax of the store.
        /// Repository Interaction: Runs StoredProcedure.StoreShopManage with ActionId DefaultNumber.Two.
        /// Response Details: The lines and the totals.
        /// </remarks>
        /// <returns>The cart.</returns>
        Task<StoreCartResult> GetCartAsync();

        /// <summary>
        /// Reads one page of the orders of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the My Orders tab.
        /// Request Flow: IStoreShopService.GetMyOrdersAsync() -> IStoreShopRepository.GetMyOrdersAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Only the orders of the signed-in member, filtered, searched, sorted and paged in SQL.
        /// Repository Interaction: Runs StoredProcedure.StoreShopManage with ActionId DefaultNumber.Six.
        /// Response Details: A PagedResult of StoreMyOrderRowResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the status filter.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<StoreMyOrderRowResult>> GetMyOrdersAsync(StoreMyOrderQueryDTO query);

        /// <summary>
        /// Reads one order of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The order details of the My Orders tab.
        /// Request Flow: IStoreShopService.GetMyOrderAsync() -> IStoreShopRepository.GetMyOrderAsync() -> SQL Server.
        /// Validation Details: None; the identifier DTO was validated before the action ran.
        /// Business Logic: The order only when it is the signed-in member's own.
        /// Repository Interaction: Runs StoredProcedure.StoreShopManage with ActionId DefaultNumber.Seven.
        /// Response Details: The detail, or null when the member has no such order.
        /// </remarks>
        /// <param name="input">The order identifier.</param>
        /// <returns>The order, or null.</returns>
        Task<StoreMyOrderDetailResult?> GetMyOrderAsync(StoreOrderIdDTO input);

        /// <summary>
        /// Reads one page of the receipts of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the My Receipts tab.
        /// Request Flow: IStoreShopService.GetMyReceiptsAsync() -> IStoreShopRepository.GetMyReceiptsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Only the sales of which the signed-in member is the buyer.
        /// Repository Interaction: Runs StoredProcedure.StoreShopManage with ActionId DefaultNumber.Nine.
        /// Response Details: A PagedResult of StoreMyReceiptRowResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<StoreMyReceiptRowResult>> GetMyReceiptsAsync(StoreMyReceiptQueryDTO query);

        /// <summary>
        /// Reads one receipt of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The receipt view and print of the My Receipts tab.
        /// Request Flow: IStoreShopService.GetMyReceiptAsync() -> IStoreShopRepository.GetMyReceiptAsync() -> SQL Server.
        /// Validation Details: None; the lookup DTO was validated before the action ran.
        /// Business Logic: The sale only when its buyer is the signed-in member.
        /// Repository Interaction: Runs StoredProcedure.StoreShopManage with ActionId DefaultNumber.Ten.
        /// Response Details: The sale detail of the Sales tab, or null when the member has no such receipt.
        /// </remarks>
        /// <param name="lookup">The sale identifier or the receipt number.</param>
        /// <returns>The sale, or null.</returns>
        Task<StoreSaleDetailResult?> GetMyReceiptAsync(StoreSaleLookupDTO lookup);

        /// <summary>
        /// Reads one page of the returns of the sales of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the My Returns tab.
        /// Request Flow: IStoreShopService.GetMyReturnsAsync() -> IStoreShopRepository.GetMyReturnsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Only the returns of sales of which the signed-in member is the buyer.
        /// Repository Interaction: Runs StoredProcedure.StoreShopManage with ActionId DefaultNumber.Eleven.
        /// Response Details: A PagedResult of StoreReturnBaseResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<StoreReturnBaseResult>> GetMyReturnsAsync(StoreMyReturnQueryDTO query);

        /// <summary>
        /// Reads the delivery fee of the cart of the signed-in member for a ZIP code.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the fee and the total in the cart before the order is placed.
        /// Request Flow: IStoreShopService.GetDeliveryFeeAsync() -> IStoreShopRepository.GetDeliveryFeeAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The zone with the longest ZIP prefix that matches, its fee (0 above the free-above amount) and the totals of the cart.
        /// Repository Interaction: Runs StoredProcedure.StoreShopManage with ActionId DefaultNumber.Twelve.
        /// Response Details: The fee row: Result 1, or a refusal code.
        /// </remarks>
        /// <param name="query">The ZIP code.</param>
        /// <returns>The fee.</returns>
        Task<StoreDeliveryFeeResult> GetDeliveryFeeAsync(StoreDeliveryFeeQueryDTO query);

        /// <summary>
        /// Reads the delivery zones the member can order to.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the zones, their ZIP prefixes and fees in the cart.
        /// Request Flow: IStoreShopService.GetDeliveryZonesAsync() -> IStoreShopRepository.GetDeliveryZonesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The active live zones of the parish by name, at most 50; none while delivery is not available.
        /// Repository Interaction: Runs StoredProcedure.StoreShopManage with ActionId DefaultNumber.Thirteen.
        /// Response Details: The zones.
        /// </remarks>
        /// <returns>The zones.</returns>
        Task<List<StoreDeliveryZoneBaseResult>> GetDeliveryZonesAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds, changes or removes one cart line of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add To Cart button and the quantity editor of the cart.
        /// Request Flow: IStoreShopService.SaveCartLineAsync() -> IStoreShopRepository.SaveCartLineAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure refuses when ordering is off, sets the quantity of the item in the cart and removes the line at 0.
        /// Repository Interaction: Runs StoredProcedure.StoreShopManage with ActionId DefaultNumber.Three.
        /// Response Details: The outcome row: 1 and the number of cart lines, or a refusal code.
        /// </remarks>
        /// <param name="input">The item and the quantity.</param>
        /// <returns>The outcome.</returns>
        Task<StoreCartOutcomeResult> SaveCartLineAsync(StoreCartLineDTO input);

        /// <summary>
        /// Empties the cart of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Clear Cart button.
        /// Request Flow: IStoreShopService.ClearCartAsync() -> IStoreShopRepository.ClearCartAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure refuses when ordering is off and deletes the cart lines of the member.
        /// Repository Interaction: Runs StoredProcedure.StoreShopManage with ActionId DefaultNumber.Four.
        /// Response Details: The outcome row: 1, or a refusal code.
        /// </remarks>
        /// <returns>The outcome.</returns>
        Task<StoreCartOutcomeResult> ClearCartAsync();

        /// <summary>
        /// Places an order from the cart and reserves the stock.
        /// </summary>
        /// <remarks>
        /// Purpose: The Place Order button of the cart.
        /// Request Flow: IStoreShopService.PlaceOrderAsync() -> IStoreShopRepository.PlaceOrderAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the items, the available stock and the limits, numbers the order, saves the prices and tax, reserves the stock and clears the cart in one transaction.
        /// Repository Interaction: Runs StoredProcedure.StoreShopManage with ActionId DefaultNumber.Five.
        /// Response Details: The outcome row: 1 and the order, or a refusal code.
        /// </remarks>
        /// <param name="input">The note and the key.</param>
        /// <returns>The outcome.</returns>
        Task<StoreOrderPlaceOutcomeResult> PlaceOrderAsync(StoreOrderPlaceDTO input);

        /// <summary>
        /// Cancels an order of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel Order button of My Orders.
        /// Request Flow: IStoreShopService.CancelMyOrderAsync() -> IStoreShopRepository.CancelMyOrderAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure cancels only an own order that is New or Confirmed and releases its reservations.
        /// Repository Interaction: Runs StoredProcedure.StoreShopManage with ActionId DefaultNumber.Eight.
        /// Response Details: The outcome row: 1 when done, or a refusal code.
        /// </remarks>
        /// <param name="input">The order and the reason.</param>
        /// <returns>The outcome.</returns>
        Task<StoreOutcomeResult> CancelMyOrderAsync(StoreMyOrderCancelDTO input);

        #endregion POST Methods
    }
}
