namespace CatholicConnect.Event.Infrastructure.Models.Input.Donation
{
    /// <summary>
    /// Input DTO of a donation (add and edit, decision P8-4): the donor name, the payment type (a Payment Type of the parish), the amount and the donation date.
    /// </summary>
    public class DonationDTO
    {
        /// <summary>
        /// Gets or sets the donor name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the payment type (a row of the parish's Payment Type lookup).
        /// </summary>
        public int PaymentTypeId { get; set; }

        /// <summary>
        /// Gets or sets the amount, in the currency of the event.
        /// </summary>
        public decimal Amount { get; set; }

        /// <summary>
        /// Gets or sets the donation date (yyyy-MM-dd); it cannot be in the future in the event's time zone.
        /// </summary>
        public string DonationDate { get; set; } = string.Empty;
    }
}
