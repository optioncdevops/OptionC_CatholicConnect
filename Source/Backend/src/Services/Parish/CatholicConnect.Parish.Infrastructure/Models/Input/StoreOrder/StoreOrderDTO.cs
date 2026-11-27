namespace CatholicConnect.Parish.Infrastructure.Models.Input.StoreOrder
{
    /// <summary>
    /// The identifier of one order: the key an order is read, changed, completed, cancelled or extended by. Bound from the query string of the reads and the body of the writes.
    /// </summary>
    public class StoreOrderIdDTO
    {
        /// <summary>Gets or sets the order identifier (required, above 0).</summary>
        public long OrderId { get; set; }
    }

    /// <summary>
    /// Query of the order queue of the parish office: the shared paging, search (the order number or the member name starts with the text) and sort (date, the default and newest first,
    /// number, total or expires), and the filters. Bound from the query string of StoreOrderController.GetOrders and ExportOrders.
    /// </summary>
    public class StoreOrderQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the order status the queue is filtered by (1 to 6), or null.</summary>
        public byte? OrderStatus { get; set; }

        /// <summary>Gets or sets the first day of the queue (parish-local), or null.</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the last day of the queue (parish-local), or null.</summary>
        public DateTime? DateTo { get; set; }

        /// <summary>Gets or sets the member the queue is filtered by, or null.</summary>
        public int? MemberId { get; set; }

        /// <summary>Gets or sets the number of hours ahead: only open orders whose hold ends within them are listed, or null.</summary>
        public int? ExpiringHours { get; set; }
    }

    /// <summary>
    /// Input DTO of a status change of an order: the new status (Confirmed, Packed or Ready For Pickup) and an optional note for the status history. Bound from the JSON body of
    /// StoreOrderController.ChangeOrderStatus.
    /// </summary>
    public class StoreOrderStatusDTO: StoreOrderIdDTO
    {
        /// <summary>Gets or sets the status the order moves to: 2 Confirmed, 3 Packed or 4 Ready For Pickup.</summary>
        public byte ToStatus { get; set; }

        /// <summary>Gets or sets the note written in the status history (at most 250 characters), or null.</summary>
        public string? Note { get; set; }
    }

    /// <summary>
    /// Input DTO of the completion of an order at pickup: the payments received (the order total is paid at the office) and the key of the submission. Bound from the JSON body of
    /// StoreOrderController.CompleteOrder. The notes of the base are written in the status history.
    /// </summary>
    public class StoreOrderCompleteDTO: StoreSaleBaseDTO
    {
        /// <summary>Gets or sets the order completed (required, above 0).</summary>
        public long OrderId { get; set; }

        /// <summary>Gets or sets the payments of the order (each method at most once).</summary>
        public List<StoreSalePaymentDTO> Payments { get; set; } = [];
    }

    /// <summary>
    /// Input DTO of the cancellation of an order by the parish office: the reason is required. Bound from the JSON body of StoreOrderController.CancelOrder.
    /// </summary>
    public class StoreOrderCancelDTO: StoreOrderIdDTO
    {
        /// <summary>Gets or sets the reason of the cancellation (required, at most 250 characters).</summary>
        public string Reason { get; set; } = string.Empty;
    }

    /// <summary>
    /// One notification to a member about an order (Parish.Notification): built by the order service after an order is confirmed, made ready, cancelled by the parish office or expired;
    /// never bound from a request.
    /// </summary>
    public class StoreOrderNotificationDTO
    {
        /// <summary>Gets or sets the parish of the notification.</summary>
        public int ParishId { get; set; }

        /// <summary>Gets or sets the sign-in user of the member who is told.</summary>
        public int ToUserId { get; set; }

        /// <summary>Gets or sets the user who made the change, or null for the expiry job.</summary>
        public int? FromUserId { get; set; }

        /// <summary>Gets or sets the title (at most 200 characters).</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the text (at most 2000 characters), or null.</summary>
        public string? Content { get; set; }

        /// <summary>Gets or sets the page the notification opens (at most 200 characters), or null.</summary>
        public string? LinkPath { get; set; }
    }

    /// <summary>
    /// Input DTO of the extension of the hold of an open order. Bound from the JSON body of StoreOrderController.ExtendOrder.
    /// </summary>
    public class StoreOrderExtendDTO: StoreOrderIdDTO
    {
        /// <summary>Gets or sets the hours added to the end of the hold, 1 to 720.</summary>
        public int Hours { get; set; }
    }
}
