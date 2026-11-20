namespace CatholicConnect.EDCommon.Infrastructure.Models.Output.CfrLaunch
{
    /// <summary>
    /// What CFR answers when the one-time launch code of the app hub is exchanged (CFRLaunch/ExchangeToken): who launched the app and the token the
    /// App Switcher widget sends back to CFR.
    /// </summary>
    public class CfrLaunchExchangeResult
    {
        /// <summary>
        /// Gets or sets the identifier of the person in CFR.
        /// </summary>
        public Guid CfrUserId { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address CFR proved for the person; the only value the account is matched on.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the CFR user token that the App Switcher widget sends to CFR.
        /// </summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the identifier of this product in CFR, so the widget does not offer the current app.
        /// </summary>
        public Guid ProductId { get; set; }
    }

    /// <summary>
    /// The JSON envelope CFR wraps the exchange answer in.
    /// </summary>
    public class CfrLaunchEnvelopeResult
    {
        /// <summary>
        /// Gets or sets the exchange answer, or null when CFR sent none.
        /// </summary>
        public CfrLaunchExchangeResult? ResultData { get; set; }
    }
}
