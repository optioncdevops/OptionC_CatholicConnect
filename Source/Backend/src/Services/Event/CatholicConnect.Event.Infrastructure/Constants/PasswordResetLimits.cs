namespace CatholicConnect.Event.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the forgot / reset password flow, passed to Event.usp_PasswordReset_Manage so the rule is written once, here.
    /// </summary>
    public static class PasswordResetLimits
    {
        /// <summary>The number of random bytes of a reset token (64 hexadecimal characters).</summary>
        public const int TokenByteLength = 32;

        /// <summary>Minutes a reset link stays valid: 24 hours.</summary>
        public const int ExpiryMinutes = 1440;

        /// <summary>The most reset requests one account may make in WindowMinutes.</summary>
        public const int MaxRequests = 3;

        /// <summary>The window of the rate limit, in minutes.</summary>
        public const int WindowMinutes = 15;

        /// <summary>The longest token the reset form may send (a generated token is 64 characters).</summary>
        public const int TokenMaxLength = 256;

        /// <summary>The path of the reset page of the Event app; the mailed link is the trusted origin of the request plus this path and the token.</summary>
        public const string ResetPagePath = "/reset-password";

        /// <summary>The length of the SHA-256 hash of a token in hexadecimal (Access.PasswordResetRequests.TokenHash char(64)).</summary>
        public const int TokenHashLength = 64;
    }
}
