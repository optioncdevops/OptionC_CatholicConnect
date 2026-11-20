namespace CatholicConnect.Event.Infrastructure.Models.Output.Booking
{
    /// <summary>
    /// The answer of Event.usp_Payment_Manage ActionId 1 (start the payment of a booking): the new payment and what the provider needs to open its payment page.
    /// </summary>
    public class PaymentStartResult
    {
        /// <summary>
        /// Gets or sets the new payment identifier when above 0, or 0 not the participant's booking, -6 the event is Completed, -21 the booking does not wait for payment.
        /// </summary>
        public int Result { get; set; }

        /// <summary>
        /// Gets or sets the amount to pay: the stored total of the booking.
        /// </summary>
        public decimal Amount { get; set; }

        /// <summary>
        /// Gets or sets the organisation that owns the event (the provider's OrgId of the legacy).
        /// </summary>
        public int OrgId { get; set; }

        /// <summary>
        /// Gets or sets the booking code.
        /// </summary>
        public string BookingCode { get; set; } = string.Empty;
    }

    /// <summary>
    /// The answer of Event.usp_Payment_Manage ActionId 2 (complete a payment): the outcome and the booking it belongs to.
    /// </summary>
    public class PaymentCompleteResult
    {
        /// <summary>
        /// Gets or sets the outcome: 1 paid now, 2 already paid, 0 not the participant's payment, -22 the provider reports a failure, -23 the payment was already closed as failed,
        /// -24 the reported amount is not the stored amount.
        /// </summary>
        public int Result { get; set; }

        /// <summary>
        /// Gets or sets the booking of the payment, or 0 when the payment was not found.
        /// </summary>
        public int BookingId { get; set; }
    }

    /// <summary>
    /// The result codes of Event.usp_Payment_Manage ActionId 1 (start a payment); a value above 0 is the new payment identifier.
    /// </summary>
    public enum PaymentStartStatus
    {
        /// <summary>The event is Completed and locked.</summary>
        Completed = -6,

        /// <summary>The booking is not Pending Payment (it is Confirmed or Cancelled, or its total is 0).</summary>
        NotPending = -21,

        /// <summary>Not a booking of the participant.</summary>
        NotFound = 0
    }

    /// <summary>
    /// The result codes of Event.usp_Payment_Manage ActionId 2 (complete a payment).
    /// </summary>
    public enum PaymentCompleteStatus
    {
        /// <summary>The provider reports a failure; the payment is Failed and the booking stays Pending Payment.</summary>
        Failed = -22,

        /// <summary>The payment was already closed as Failed.</summary>
        AlreadyClosed = -23,

        /// <summary>The amount the provider reports is not the stored amount; the payment is Failed.</summary>
        AmountMismatch = -24,

        /// <summary>The provider took the payment (it is Succeeded), but the booking can no longer be confirmed: it was Cancelled or its event is Completed.</summary>
        BookingClosed = -25,

        /// <summary>Not a payment of the participant.</summary>
        NotFound = 0,

        /// <summary>Paid now: the payment is Succeeded and the booking Confirmed.</summary>
        Paid = 1,

        /// <summary>The payment was already Succeeded; nothing changed.</summary>
        AlreadyPaid = 2
    }
}
