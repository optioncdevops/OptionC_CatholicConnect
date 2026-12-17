namespace CatholicConnect.Parish.Infrastructure.Constants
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

        /// <summary>Maximum length of the one-time CFR launch code.</summary>
        public const int LaunchCodeMaxLength = 200;

        /// <summary>Maximum length of the entity-type hint of a CFR launch ("diocese", "parish", 2, 3).</summary>
        public const int LaunchEntityTypeMaxLength = 20;

        /// <summary>Minimum length of a password.</summary>
        public const int PasswordMinLength = 8;

        /// <summary>Maximum length of a password (the nvarchar(40) password parameters of the procedures).</summary>
        public const int PasswordMaxLength = 40;

        /// <summary>A new password needs a lower-case letter, an upper-case letter, a digit and a character that is none of these.</summary>
        public const string PasswordPattern = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z\d]).+$";

        /// <summary>Maximum length of a token id, the jti claim (Parish.RevokedToken.Jti nvarchar(64)).</summary>
        public const int TokenIdMaxLength = 64;

        /// <summary>The failed sign-ins of one e-mail address, inside the window, that lock the address.</summary>
        public const int SignInMaxFailures = 5;

        /// <summary>The minutes in which the failed sign-ins of one address are counted together.</summary>
        public const int SignInWindowMinutes = 15;

        /// <summary>The minutes an address stays locked after too many failed sign-ins.</summary>
        public const int SignInLockMinutes = 15;
    }

    /// <summary>
    /// Limits of the User Rights screen. The validator is authoritative and the frontend schema mirrors these values.
    /// </summary>
    public static class UserRightLimits
    {
        /// <summary>The most rights one save can carry: more than the 72 page features of the Parish menu, with room to grow.</summary>
        public const int MaxRights = 200;

        /// <summary>The largest AccessRight value (2 Read Only); 0 is Deny and 1 is Read/Write.</summary>
        public const int MaxAccessRight = 2;
    }
}
