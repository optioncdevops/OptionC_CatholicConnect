namespace CatholicConnect.Payments.Constants
{
    /// <summary>
    /// The fixed values of the payment gateway contract that the services and the gateway implementations share: the signature header and length, the size of a callback body, the
    /// age limit of a hosted-page return, the shortest secrets and the life of a hosted page.
    /// </summary>
    public static class PaymentLimits
    {
        /// <summary>The header that carries the hex HMAC-SHA256 of the raw body of a provider callback.</summary>
        public const string SignatureHeader = "X-Payment-Signature";

        /// <summary>The length of a hex HMAC-SHA256 signature.</summary>
        public const int SignatureLength = 64;

        /// <summary>The largest callback body that is read and checked, in bytes (a larger body fails the signature check).</summary>
        public const int CallbackBodyMaxBytes = 8192;

        /// <summary>The age, in seconds, past which a signed hosted-page return is no longer accepted (the return carries its time).</summary>
        public const int ReturnMaxAgeSeconds = 300;

        /// <summary>The shortest callback secret accepted; an empty or shorter secret refuses every callback.</summary>
        public const int CallbackSecretMinLength = 32;

        /// <summary>The shortest passphrase the merchant keys are encrypted with in SQL Server.</summary>
        public const int EncryptionKeyMinLength = 32;

        /// <summary>The longest passphrase the merchant keys are encrypted with (the SQL parameter is nvarchar(200)).</summary>
        public const int EncryptionKeyMaxLength = 200;

        /// <summary>The life of a hosted page in minutes when the provider does not say (the provider's one-time token lasts 30 minutes).</summary>
        public const int HostedPageMinutes = 30;

        /// <summary>The result code of the provider that means the call was accepted.</summary>
        public const int ResultCodeAccepted = 0;

        /// <summary>The result code used when the provider's answer cannot be read.</summary>
        public const int ResultCodeUnreadable = 99;
    }
}
