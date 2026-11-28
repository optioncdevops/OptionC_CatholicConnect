namespace CatholicConnect.Parish.Infrastructure.Models.Input.StoreReturn
{
    /// <summary>
    /// One line of a return: the sale line, the quantity and whether the units go back to stock.
    /// </summary>
    public class StoreReturnLineDTO
    {
        /// <summary>Gets or sets the sale line returned from (required).</summary>
        public long SaleLineId { get; set; }

        /// <summary>Gets or sets the quantity returned, 1 or more and not above what can still be returned.</summary>
        public int Quantity { get; set; }

        /// <summary>Gets or sets a value indicating whether the units go back to stock (false for damaged units).</summary>
        public bool Restock { get; set; }
    }

    /// <summary>
    /// Input DTO of a return and its refund. The user who saves it is the approver. Bound from the JSON body of StoreReturnController.SaveReturn.
    /// </summary>
    public class StoreReturnDTO: StoreSaleBaseDTO
    {
        /// <summary>Gets or sets the sale the units come back from (required).</summary>
        public long SaleId { get; set; }

        /// <summary>Gets or sets the reason of the return (required, at most 250 characters).</summary>
        public string Reason { get; set; } = string.Empty;

        /// <summary>Gets or sets the refund method: 1 Cash, 2 Card, 3 Check, 4 Other.</summary>
        public byte RefundMethod { get; set; }

        /// <summary>Gets or sets the lines of the return (one or more different sale lines).</summary>
        public List<StoreReturnLineDTO> Lines { get; set; } = [];
    }

    /// <summary>
    /// Query of the returns list: the shared paging, search (the return number or the receipt number starts with the text) and sort (date, the default and newest first, number or
    /// amount), the day range and the sale. Bound from the query string of StoreReturnController.GetReturns and ExportReturns.
    /// </summary>
    public class StoreReturnQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the first day of the list (parish-local), or null.</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the last day of the list (parish-local), or null.</summary>
        public DateTime? DateTo { get; set; }

        /// <summary>Gets or sets the sale the list is filtered by, or null.</summary>
        public long? SaleId { get; set; }
    }

    /// <summary>
    /// The return to read. Bound from the query string of StoreReturnController.GetReturn.
    /// </summary>
    public class StoreReturnIdDTO
    {
        /// <summary>Gets or sets the return identifier (required).</summary>
        public long ReturnId { get; set; }
    }
}
