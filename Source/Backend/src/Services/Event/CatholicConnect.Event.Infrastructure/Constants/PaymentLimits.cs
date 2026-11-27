namespace CatholicConnect.Event.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the return of an online payment (script 131). The lengths equal the columns of Event.BookingPayment; the validator is authoritative and the frontend
    /// mirrors these values.
    /// </summary>
    public static class PaymentLimits
    {
        /// <summary>The longest provider reference (Event.BookingPayment.ProviderReference varchar(100)).</summary>
        public const int ReferenceMaxLength = 100;

        /// <summary>The longest provider result text (Event.BookingPayment.ResultDetails nvarchar(500)).</summary>
        public const int DetailsMaxLength = 500;

        /// <summary>How long the Event service waits for the payment provider to answer, in seconds, before it gives up and the booking stays Pending Payment.</summary>
        public const int ProviderTimeoutSeconds = 10;
    }
}
