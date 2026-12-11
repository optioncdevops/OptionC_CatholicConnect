namespace CatholicConnect.JobPortal.Infrastructure.Constants
{
    /// <summary>
    /// Field limits of the Job Portal sign-in, shared by the validators and the service (rule 0.20).
    /// </summary>
    public static class AuthenticationLimits
    {
        /// <summary>The longest CFR launch code accepted (the same limit as the Diocese, Donor and Event launch).</summary>
        public const int LaunchCodeMaxLength = 200;

        /// <summary>The longest e-mail matched against the accounts (JobPortal.Account.Email, dbo.UserDetails.Email).</summary>
        public const int EmailMaxLength = 255;

        /// <summary>The shortest new password (the parish site's rule for dbo.UserDetails, as the Parish and Diocese validators).</summary>
        public const int PasswordMinLength = 8;

        /// <summary>The longest password (the nvarchar(40) password parameters of the procedures).</summary>
        public const int PasswordMaxLength = 40;

        /// <summary>A new password needs a lower-case letter, an upper-case letter, a digit and a character that is none of these (the Parish and Diocese rule).</summary>
        public const string PasswordPattern = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z\d]).+$";

        /// <summary>An e-mail of the password sign-in and Forgot Password is printable ASCII only (outer spaces aside: the service trims them), so a control or
        /// look-alike character can never reach the lookup or open a second lockout counter for the same person (security review of JP0b).</summary>
        public const string EmailPrintableAsciiPattern = @"^ *[\x21-\x7E]+ *$";
    }

    /// <summary>
    /// The lockout of the password sign-in (phase JP0b), passed to JobPortal.usp_Authentication_SignIn so the rule is written once, here.
    /// </summary>
    public static class SignInLimits
    {
        /// <summary>The wrong passwords for one e-mail, within the window, that lock it.</summary>
        public const int MaxFailures = 5;

        /// <summary>The length of the counting window, in minutes.</summary>
        public const int WindowMinutes = 15;

        /// <summary>How long a locked e-mail stays locked, in minutes.</summary>
        public const int LockMinutes = 15;
    }

    /// <summary>
    /// Limits of the forgot / reset password flow (phase JP0b), passed to JobPortal.usp_PasswordReset_Manage so each rule is written once, here.
    /// </summary>
    public static class PasswordResetLimits
    {
        /// <summary>The number of random bytes of a reset token (HashEncryption.CreateToken makes 2 hexadecimal characters per byte).</summary>
        public const int TokenByteLength = 32;

        /// <summary>The minutes a reset token stays valid after the request (one day).</summary>
        public const int ExpiryMinutes = 1440;

        /// <summary>The most reset tokens one user can be sent within the request window; further requests create nothing (the answer is the same).</summary>
        public const int MaxRequests = 3;

        /// <summary>The length of the request window, in minutes.</summary>
        public const int WindowMinutes = 60;

        /// <summary>The longest token text the API accepts (the real token has 64 characters; anything longer is refused before it is hashed).</summary>
        public const int TokenMaxLength = 256;

        /// <summary>The length of the stored hash: the SHA-256 of the token as lower-case hexadecimal (JobPortal.PasswordReset.TokenHash char(64)).</summary>
        public const int TokenHashLength = 64;

        /// <summary>The shortest time a Forgot Password answer takes, in milliseconds: every answer waits until then, so the time of the answer does not tell a
        /// known e-mail (token stored, mail sent) from an unknown one (security review of JP0b).</summary>
        public const int MinimumAnswerMilliseconds = 1500;
    }
}
