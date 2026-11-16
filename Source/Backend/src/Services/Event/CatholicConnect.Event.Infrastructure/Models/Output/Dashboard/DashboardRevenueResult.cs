namespace CatholicConnect.Event.Infrastructure.Models.Output.Dashboard
{
    /// <summary>
    /// Output model of one revenue row of the dashboard: the sum of the Confirmed bookings in one currency.
    /// </summary>
    public class DashboardRevenueResult
    {
        /// <summary>
        /// Gets or sets the ISO currency code of the events.
        /// </summary>
        public string CurrencyCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the total of the Confirmed bookings in the currency.
        /// </summary>
        public decimal Amount { get; set; }
    }
}
