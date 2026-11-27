namespace CatholicConnect.Payments.Gateway
{
    /// <summary>
    /// The provider-neutral seam of online card payment: open a hosted checkout page, optionally ask the status of a payment and optionally refund one. Card data is entered only on
    /// the provider's hosted page; this seam never sees it. Two implementations: <see cref="FakePaymentGateway"/> (no provider, no money) and <see cref="MattMoneyPaymentGateway"/>.
    /// </summary>
    public interface IPaymentGateway
    {
        /// <summary>Gets the name of the provider (Fake or MattMoney).</summary>
        string ProviderName { get; }

        /// <summary>Gets a value indicating whether the gateway can refund a payment by itself (false: every refund is made by hand and closed in the store).</summary>
        bool SupportsRefund { get; }

        /// <summary>Gets a value indicating whether the gateway can answer the status of a payment.</summary>
        bool SupportsStatusInquiry { get; }

        /// <summary>
        /// Opens the hosted page of one payment.
        /// </summary>
        /// <remarks>
        /// Purpose: Start the checkout of an order at the provider.
        /// Business Logic: The amount is bound to the page; a transport failure or an HTTP error is answered as Unavailable, never thrown, so the caller can record a start failure.
        /// Response Details: The outcome with the page address and its expiry.
        /// </remarks>
        /// <param name="request">The merchant, the payment, the amount and the payer.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The answer of the provider.</returns>
        Task<PaymentCheckoutResult> StartCheckoutAsync(PaymentCheckoutRequest request, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asks the provider the status of a payment.
        /// </summary>
        /// <remarks>
        /// Purpose: Confirm a payment whose callback did not arrive, where the provider offers the call.
        /// Business Logic: A gateway without the call answers Unknown.
        /// Response Details: The outcome with the status when known.
        /// </remarks>
        /// <param name="request">The merchant and the payment.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The answer of the provider.</returns>
        Task<PaymentStatusResult> GetStatusAsync(PaymentStatusRequest request, CancellationToken cancellationToken = default);

        /// <summary>
        /// Refunds a payment in full or in part.
        /// </summary>
        /// <remarks>
        /// Purpose: Give the money back to the original card.
        /// Business Logic: Called after the database commit, never inside a transaction; the refund id is the idempotency key. A gateway without the call answers Unsupported.
        /// Response Details: The outcome with the refund reference when done.
        /// </remarks>
        /// <param name="request">The payment, the amount and the refund identity.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The answer of the provider.</returns>
        Task<PaymentRefundResult> RefundAsync(PaymentRefundRequest request, CancellationToken cancellationToken = default);
    }
}
