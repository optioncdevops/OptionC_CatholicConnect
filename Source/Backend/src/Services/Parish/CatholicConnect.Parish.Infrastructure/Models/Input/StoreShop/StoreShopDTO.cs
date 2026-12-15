namespace CatholicConnect.Parish.Infrastructure.Models.Input.StoreShop
{
    /// <summary>
    /// Input DTO of one cart line of the signed-in member: the item and the quantity (0 removes the line). The price is the current price of the item on the server. Bound from the JSON
    /// body of StoreShopController.SaveCartLine.
    /// </summary>
    public class StoreCartLineDTO
    {
        /// <summary>Gets or sets the item put in the cart (required, above 0).</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the quantity, 0 to 99,999 (0 removes the line).</summary>
        public int Quantity { get; set; }
    }

    /// <summary>
    /// The gift part of an order: who the gift is for (name and e-mail address) and an optional message. An order without it is for the member.
    /// </summary>
    public class StoreOrderGiftDTO
    {
        /// <summary>Gets or sets the name of the person the gift is for.</summary>
        public string RecipientName { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail address of the person the gift is for.</summary>
        public string RecipientEmail { get; set; } = string.Empty;

        /// <summary>Gets or sets the contact number of the person the gift is for.</summary>
        public string RecipientPhone { get; set; } = string.Empty;

        /// <summary>Gets or sets the optional gift message.</summary>
        public string? Message { get; set; }
    }

    /// <summary>
    /// Input DTO of the placing of an order from the cart: the note of the member, the key of the submission (a repeated key answers the first order), the fulfilment type and, for a
    /// delivery, the address (copied into the order). The member and the parish
    /// are the token's. Bound from the JSON body of StoreShopController.PlaceOrder.
    /// </summary>
    public class StoreOrderPlaceDTO: StoreSaleBaseDTO
    {
        /// <summary>Gets or sets the fulfilment type: 1 Pickup (the default) or 2 Delivery.</summary>
        public byte FulfilmentType { get; set; } = StoreLimits.FulfilmentPickup;

        /// <summary>Gets or sets the payment mode: 2 Pay Online (the default and the only value the API accepts: the order is placed Awaiting Payment; 1 Pay At Handover is no longer offered).</summary>
        public byte PaymentMode { get; set; } = StorePaymentLimits.PaymentModeOnline;

        /// <summary>Gets or sets the delivery address (required for a delivery, ignored for a pickup), or null. Personal data: never logged.</summary>
        public StoreDeliveryAddressDTO? Address { get; set; }

        /// <summary>Gets or sets the gift details, or null when the order is for the member. Personal data: never logged.</summary>
        public StoreOrderGiftDTO? Gift { get; set; }
    }

    /// <summary>
    /// Input DTO of the cancellation of an order by the member who placed it: the reason is optional. Bound from the JSON body of StoreShopController.CancelMyOrder.
    /// </summary>
    public class StoreMyOrderCancelDTO: StoreOrderIdDTO
    {
        /// <summary>Gets or sets the reason of the cancellation (at most 250 characters), or null.</summary>
        public string? Reason { get; set; }
    }

    /// <summary>
    /// Query of the orders of the signed-in member: the shared paging, search (the order number starts with the text) and sort (date, the default and newest first, number, total or
    /// expires) and the status filter. Bound from the query string of StoreShopController.GetMyOrders.
    /// </summary>
    public class StoreMyOrderQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the order status the list is filtered by (1 to 6), or null.</summary>
        public byte? OrderStatus { get; set; }
    }

    /// <summary>
    /// Query of the receipts of the signed-in member: the shared paging, search (the receipt number starts with the text) and sort (date, the default and newest first, receipt or
    /// total). Bound from the query string of StoreShopController.GetMyReceipts.
    /// </summary>
    public class StoreMyReceiptQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Query of the returns of the sales of the signed-in member: the shared paging, search (the return or receipt number starts with the text) and sort (date, the default and newest
    /// first, number or amount). Bound from the query string of StoreShopController.GetMyReturns.
    /// </summary>
    public class StoreMyReturnQueryDTO: PagedQueryDTO
    {
    }
}
