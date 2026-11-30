namespace CatholicConnect.Parish.Infrastructure.Models.Input.StoreSalesReport
{
    /// <summary>
    /// Query of the daily sales report: the shared paging and sort (date, the default and newest first, total) and the period of parish-local days (by default this month up to
    /// today, at most 366 days). Bound from the query string of StoreSalesReportController.GetDailySales and ExportDailySales.
    /// </summary>
    public class StoreDailySalesQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the first day of the period, or null for the first day of the month of DateTo.</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the last day of the period, or null for today.</summary>
        public DateTime? DateTo { get; set; }
    }

    /// <summary>
    /// Query of the item sales report: the shared paging, search (the item name contains the text, the code starts with it) and sort (name, the default, code, sold or net amount),
    /// the period and the category. Bound from the query string of StoreSalesReportController.GetItemSales and ExportItemSales.
    /// </summary>
    public class StoreItemSalesQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the first day of the period, or null for the first day of the month of DateTo.</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the last day of the period, or null for today.</summary>
        public DateTime? DateTo { get; set; }

        /// <summary>Gets or sets the category the report is filtered by, or null for every category.</summary>
        public int? CategoryId { get; set; }
    }
}
