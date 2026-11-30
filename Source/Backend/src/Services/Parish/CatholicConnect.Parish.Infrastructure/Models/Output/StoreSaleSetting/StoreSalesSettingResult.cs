namespace CatholicConnect.Parish.Infrastructure.Models.Output.StoreSaleSetting
{
    /// <summary>
    /// The sales settings of the store (Parish.usp_StoreSale_Manage ActionId 10; the defaults when the parish has no row yet).
    /// </summary>
    public class StoreSalesSettingResult
    {
        /// <summary>Gets or sets the tax rate of the store in percent.</summary>
        public decimal TaxRate { get; set; }

        /// <summary>Gets or sets the prefix of the receipt numbers.</summary>
        public string ReceiptPrefix { get; set; } = string.Empty;

        /// <summary>Gets or sets the footer text of a receipt, or null.</summary>
        public string? ReceiptFooter { get; set; }

        /// <summary>Gets or sets the days after a sale in which a return is accepted, or null for no limit.</summary>
        public int? ReturnPeriodDays { get; set; }

        /// <summary>Gets or sets the highest discount in percent a user other than Admin and Pastor may give.</summary>
        public decimal StaffMaxDiscountPercent { get; set; }

        /// <summary>Gets or sets the currency code of the store settings, or null.</summary>
        public string? Currency { get; set; }

        /// <summary>Gets or sets when the settings were last saved (UTC), or null when never.</summary>
        public DateTime? UpdatedAt { get; set; }
    }
}
