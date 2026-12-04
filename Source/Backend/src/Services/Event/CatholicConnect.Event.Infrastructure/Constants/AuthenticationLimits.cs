namespace CatholicConnect.Event.Infrastructure.Constants
{
    /// <summary>
    /// Field limits and formats of the sign-in forms. The lengths equal the columns of dbo.UserDetails; the password rule is the legacy
    /// portal's rule for a new password. The frontend validator mirrors these values. The limits of this service live in the
    /// Infrastructure project because the validators (API) and the parameter sizes of the repositories both use them, and Infrastructure
    /// is the one project both can see.
    /// </summary>
    public static class AuthenticationLimits
    {
        /// <summary>Maximum length of an e-mail address (dbo.UserDetails.Email).</summary>
        public const int EmailMaxLength = 255;

        /// <summary>Maximum length of an e-mail address as the standard allows it (RFC 5321: 254 characters); the sign-in and forgot-password forms refuse a longer one even though the column holds 255.</summary>
        public const int EmailAddressMaxLength = 254;

        /// <summary>Maximum length of the one-time code CFR puts in the launch URL.</summary>
        public const int LaunchCodeMaxLength = 200;

        /// <summary>Minimum length of a password.</summary>
        public const int PasswordMinLength = 8;

        /// <summary>Maximum length of a password (the nvarchar(40) password parameters of the procedures).</summary>
        public const int PasswordMaxLength = 40;

        /// <summary>A new password needs a lower-case letter, an upper-case letter, a digit and a character that is none of these.</summary>
        public const string PasswordPattern = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z\d]).+$";

        /// <summary>The wrong passwords one e-mail address may type within SignInWindowMinutes before it is locked.</summary>
        public const int SignInMaxFailures = 5;

        /// <summary>The window in minutes in which the wrong passwords are counted.</summary>
        public const int SignInWindowMinutes = 15;

        /// <summary>The minutes an e-mail address stays locked once SignInMaxFailures is reached.</summary>
        public const int SignInLockMinutes = 15;

        /// <summary>The size of the jti claim of an access token (a GUID in text form is 36 characters; Event.RevokedToken.Jti is 64).</summary>
        public const int TokenIdMaxLength = 64;
    }
}
