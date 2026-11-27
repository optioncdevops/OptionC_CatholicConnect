namespace CatholicConnect.Parish.Infrastructure.Models.Input.StoreSaleSetting
{
    /// <summary>
    /// Input DTO of the sales settings of the store (one row for each parish). Bound from the JSON body of StoreSaleSettingController.SaveSalesSettings.
    /// </summary>
    public class StoreSalesSettingDTO
    {
        /// <summary>Gets or sets the tax rate of the store in percent, 0 to 100.</summary>
        public decimal TaxRate { get; set; }

        /// <summary>Gets or sets the prefix of the receipt numbers, 1 to 10 letters or digits.</summary>
        public string ReceiptPrefix { get; set; } = string.Empty;

        /// <summary>Gets or sets the text printed at the bottom of a receipt (at most 250 characters), or null.</summary>
        public string? ReceiptFooter { get; set; }

        /// <summary>Gets or sets the days after a sale in which a return is accepted (0 to 3650), or null for no limit.</summary>
        public int? ReturnPeriodDays { get; set; }

        /// <summary>Gets or sets the highest discount in percent (0 to 100) a user other than Admin and Pastor may give.</summary>
        public decimal StaffMaxDiscountPercent { get; set; }
    }
}
