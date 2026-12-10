namespace CatholicConnect.Event.Application.Constants
{
    /// <summary>
    /// The fixed texts of the calls to the payment provider (MattMoney, partner token API, as the Donor service uses it): the two paths of a card payment, the reference
    /// the provider keeps with a sale, and the texts of the development stub.
    /// </summary>
    public static class PaymentProviderText
    {
        /// <summary>The path of the call that turns the typed card into a token of the provider.</summary>
        public const string CreateCardAccountPath = "api/CreateCCAccount";

        /// <summary>The path of the card sale made with the token.</summary>
        public const string CardSalePath = "api/CCSale";

        /// <summary>The prefix of the reference MattMoney keeps with a sale (Custom1); the payment identifier follows it.</summary>
        public const string ReferencePrefix = "EVT-";

        /// <summary>The longest e-mail address MattMoney accepts with an account or a sale; a longer address is not sent.</summary>
        public const int EmailMaxLength = 50;

        /// <summary>The reference prefix of a payment of the development stub; the payment identifier follows it.</summary>
        public const string StubReferencePrefix = "STUB-";

        /// <summary>The card number the development stub declines; every other valid card is approved.</summary>
        public const string StubDeclinedCardNumber = "4000000000000002";

        /// <summary>The result text of an approved payment of the development stub.</summary>
        public const string StubApprovedDetails = "Development stub: nothing was charged";

        /// <summary>The result text of a declined payment of the development stub.</summary>
        public const string StubDeclinedDetails = "Development stub: card declined";
    }
}
