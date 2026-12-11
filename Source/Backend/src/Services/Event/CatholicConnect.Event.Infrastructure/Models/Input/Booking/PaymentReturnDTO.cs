namespace CatholicConnect.Event.Infrastructure.Models.Input.Booking
{
    /// <summary>
    /// What the server itself concluded from the payment provider (MattMoney) for a started payment, handed to Event.usp_Payment_Manage ActionId 2 (the legacy Confirmation values Id,
    /// RefId, ResultCode, ResultDetails and TotalAmount). Never bound from a request: BookingService.PayBookingAsync fills it from the gateway answer. The booking is confirmed only by the
    /// server's own rules for these values (the payment must be the participant's and still started, the result must be 0 and the amount must be the stored one).
    /// </summary>
    public class PaymentReturnDTO
    {
        /// <summary>
        /// Gets or sets the payment (Event.BookingPayment.Id) that the server started and sent to the provider as its Id.
        /// </summary>
        public int PaymentId { get; set; }

        /// <summary>
        /// Gets or sets the reference of the payment at the provider (the legacy RefId), or null.
        /// </summary>
        public string? ProviderReference { get; set; }

        /// <summary>
        /// Gets or sets the result code of the provider (0 = paid).
        /// </summary>
        public int ResultCode { get; set; }

        /// <summary>
        /// Gets or sets the result text of the provider, or null.
        /// </summary>
        public string? ResultDetails { get; set; }

        /// <summary>
        /// Gets or sets the amount the provider reports as paid (the legacy TotalAmount), or null when it reports none; when present it must equal the stored amount.
        /// </summary>
        public decimal? Amount { get; set; }
    }
}
