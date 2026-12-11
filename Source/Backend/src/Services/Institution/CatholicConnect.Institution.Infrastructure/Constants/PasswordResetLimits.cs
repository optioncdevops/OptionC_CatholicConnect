namespace CatholicConnect.Institution.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the forgot / set password flow of the Institution portal. They are passed to Institution.usp_PasswordReset_Manage (script 820), so each rule is written once, here.
    /// The invitation tokens of the owner portals (DPCommon InstitutionInvitationLimits) use the same byte length and hash length, so both work on the same Set Password page.
    /// </summary>
    public static class PasswordResetLimits
    {
        /// <summary>The number of random bytes of a token (HashEncryption.CreateToken makes 2 hexadecimal characters per byte).</summary>
        public const int TokenByteLength = 32;

        /// <summary>The minutes a forgot-password token stays valid after the request.</summary>
        public const int ExpiryMinutes = 30;

        /// <summary>The most tokens one account can be sent within the request window; further requests create nothing (the answer is the same).</summary>
        public const int MaxRequests = 3;

        /// <summary>The length of the request window, in minutes.</summary>
        public const int WindowMinutes = 15;

        /// <summary>The longest token text the API accepts (the real token has 64 characters; anything longer is refused before it is hashed).</summary>
        public const int TokenMaxLength = 256;

        /// <summary>The length of the stored hash: the SHA-256 of the token as lower-case hexadecimal (Institution.PasswordReset.TokenHash char(64)).</summary>
        public const int TokenHashLength = 64;
    }
}
