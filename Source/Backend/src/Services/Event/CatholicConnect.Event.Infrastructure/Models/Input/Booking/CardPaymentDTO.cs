namespace CatholicConnect.Event.Infrastructure.Models.Input.Booking
{
    /// <summary>
    /// Input DTO of the card payment of a booking (ParticipantBookingController.PayBooking). The card exists only in memory for the call: it is never stored, logged, cached or
    /// echoed back. Which booking is paid and the amount are never in the body: the id is the query and the amount is the stored total.
    /// </summary>
    public class CardPaymentDTO
    {
        /// <summary>
        /// Gets or sets the card type: 1 American Express, 2 Discover, 3 MasterCard, 4 Visa.
        /// </summary>
        public int CardType { get; set; }

        /// <summary>
        /// Gets or sets the card number, digits only (15 for American Express, otherwise 16).
        /// </summary>
        public string CardNumber { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the expiry month (1 to 12).
        /// </summary>
        public int ExpirationMonth { get; set; }

        /// <summary>
        /// Gets or sets the expiry year (four digits).
        /// </summary>
        public int ExpirationYear { get; set; }

        /// <summary>
        /// Gets or sets the card security code (3 or 4 digits).
        /// </summary>
        public string Cvv { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first name on the card.
        /// </summary>
        public string HolderFirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name on the card.
        /// </summary>
        public string HolderLastName { get; set; } = string.Empty;
    }

    /// <summary>
    /// What the gateway needs to charge a card for a started payment: the card as typed, the payment, the amount, the organisation and the payer's e-mail.
    /// </summary>
    public class CardChargeDTO
    {
        /// <summary>
        /// Gets or sets the card as typed.
        /// </summary>
        public CardPaymentDTO Card { get; set; } = new();

        /// <summary>
        /// Gets or sets the payment (Event.BookingPayment.Id) started by the server; it is the reference of the sale.
        /// </summary>
        public int PaymentId { get; set; }

        /// <summary>
        /// Gets or sets the amount to charge: the stored total of the booking.
        /// </summary>
        public decimal Amount { get; set; }

        /// <summary>
        /// Gets or sets the organisation that owns the event (dbo.OrganizationPayment.OrganizationId).
        /// </summary>
        public int OrganizationId { get; set; }

        /// <summary>
        /// Gets or sets the payer's e-mail, or null.
        /// </summary>
        public string? Email { get; set; }
    }
}
