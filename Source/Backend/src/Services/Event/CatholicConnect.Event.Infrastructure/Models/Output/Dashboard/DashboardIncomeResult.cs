namespace CatholicConnect.Event.Infrastructure.Models.Output.Dashboard
{
    /// <summary>
    /// Output model of the income of the events in one currency: the donations and the cash sponsorships.
    /// </summary>
    public class DashboardIncomeResult
    {
        /// <summary>
        /// Gets or sets the currency code of the events (ISO 4217).
        /// </summary>
        public string CurrencyCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the sum of the donations recorded for the events in this currency.
        /// </summary>
        public decimal DonationAmount { get; set; }

        /// <summary>
        /// Gets or sets the sum of the cash sponsorships of the events in this currency.
        /// </summary>
        public decimal SponsorAmount { get; set; }
    }
}
