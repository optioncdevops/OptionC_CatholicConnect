namespace CatholicConnect.Event.Application.Constants
{
    /// <summary>
    /// The fixed texts of the call to the payment provider (MattMoney), as the legacy portal wrote them: the paths, the names of the query values and the values that never change.
    /// </summary>
    public static class PaymentProviderText
    {
        /// <summary>The path of the access token call at the provider.</summary>
        public const string TokenPath = "api/MMPayment/MMAccessToken";

        /// <summary>The path of the payment page at the provider.</summary>
        public const string ProfilePath = "profile";

        /// <summary>The page of the portal the provider sends the participant back to.</summary>
        public const string ReturnPath = "payment-return";

        /// <summary>The query name of the access token on the payment page.</summary>
        public const string AccessTokenName = "AccessToken";

        /// <summary>The query name of the organisation of the event.</summary>
        public const string OrgIdName = "OrgId";

        /// <summary>The query name of the amount.</summary>
        public const string AmountName = "Amount";

        /// <summary>The query name of the payment identifier.</summary>
        public const string IdName = "Id";

        /// <summary>The query name of the return address.</summary>
        public const string RedirectUrlName = "RedirectUrl";

        /// <summary>The query name of the provider user.</summary>
        public const string UserIdName = "MMUserId";

        /// <summary>The query name of the card-account-only flag.</summary>
        public const string CardAccountOnlyName = "IsCCaccountonly";

        /// <summary>The provider user sent with every call: an Event participant has no provider account.</summary>
        public const string NoUserId = "0";

        /// <summary>The value of the card-account-only flag.</summary>
        public const string CardAccountOnly = "true";
    }
}
