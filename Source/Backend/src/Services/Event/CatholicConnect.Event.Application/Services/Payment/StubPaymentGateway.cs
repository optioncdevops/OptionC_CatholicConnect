namespace CatholicConnect.Event.Application.Services.Payment
{
    /// <summary>
    /// The payment gateway for development and testing (MattMoney:UseStub in appsettings.Development.json): it charges nothing and approves a card so Pay Now, the server's own
    /// completion of the payment and the confirmed booking can be tried without MattMoney. It works only while the API runs in the Development environment; in any other
    /// environment it reports "not set up" and a paid booking stays Pending Payment. The card number 4000000000000002 is declined so the declined path can be tried too.
    /// </summary>
    public sealed class StubPaymentGateway(IHostEnvironment environment): IPaymentGateway
    {
        /// <summary>
        /// Gets a value indicating whether the stub can be used: the API runs in Development.
        /// </summary>
        public bool IsConfigured => environment.IsDevelopment();

        /// <summary>
        /// Approves the card without any call, or declines the stub's declined test card.
        /// </summary>
        /// <remarks>
        /// Purpose: Pay Now of the booking confirmation in development.
        /// Request Flow: BookingService.PayBookingAsync() -> StubPaymentGateway.ChargeCardAsync().
        /// Validation Details: None; the validator ran before the action.
        /// Business Logic: No call leaves the API and nothing is charged. Outside Development it answers Unavailable. The card number PaymentProviderText.StubDeclinedCardNumber is
        /// Declined; every other card is Approved with a STUB- reference made from the payment identifier.
        /// Repository Interaction: None.
        /// Response Details: A CardChargeResult.
        /// </remarks>
        /// <param name="charge">The card and the started payment.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The stub's outcome.</returns>
        public Task<CardChargeResult> ChargeCardAsync(CardChargeDTO charge, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(charge);
            var result = !IsConfigured
                ? new CardChargeResult { Status = CardChargeStatus.Unavailable }
                : charge.Card.CardNumber == PaymentProviderText.StubDeclinedCardNumber
                    ? new CardChargeResult { Status = CardChargeStatus.Declined, Details = PaymentProviderText.StubDeclinedDetails }
                    : new CardChargeResult { Status = CardChargeStatus.Approved, ProviderReference = PaymentProviderText.StubReferencePrefix + charge.PaymentId.ToString(CultureInfo.InvariantCulture), Details = PaymentProviderText.StubApprovedDetails };
            return Task.FromResult(result);
        }
    }
}
