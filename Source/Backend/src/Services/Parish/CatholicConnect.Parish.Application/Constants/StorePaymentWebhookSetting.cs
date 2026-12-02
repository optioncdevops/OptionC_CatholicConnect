namespace CatholicConnect.Parish.Application.Constants
{
    /// <summary>
    /// The settings of the MattMoney webhook of the Virtual Store (section StorePayment). WebhookPathKey is the secret key (query string ?key=) of the webhook URL set on the store's product at
    /// MattMoney; MattMoney does not sign its webhook, so this key and the Organization Key the webhook carries are its two controls. It comes from user secrets or the environment, never a committed file.
    /// </summary>
    public class StorePaymentWebhookSetting
    {
        /// <summary>The name of the configuration section.</summary>
        public const string SectionName = "StorePayment";

        /// <summary>The shortest webhook path key accepted.</summary>
        public const int PathKeyMinLength = 32;

        /// <summary>Gets or sets the secret key of the webhook URL (at least 32 characters; empty turns the webhook off).</summary>
        public string WebhookPathKey { get; set; } = string.Empty;
    }
}
