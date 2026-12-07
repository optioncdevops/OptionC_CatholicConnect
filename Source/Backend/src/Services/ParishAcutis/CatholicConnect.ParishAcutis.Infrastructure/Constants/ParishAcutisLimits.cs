namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the sign-in and password fields of the Acutis portal. They equal the column types of dbo.UserDetails and the rules the
    /// frontend schema mirrors (the validator is authoritative).
    /// </summary>
    public static class AuthenticationLimits
    {
        /// <summary>The longest e-mail address (dbo.UserDetails.Email nvarchar(255)).</summary>
        public const int EmailMaxLength = 255;

        /// <summary>The shortest password a user may set.</summary>
        public const int PasswordMinLength = 8;

        /// <summary>The longest password a user may type (the nvarchar(40) password parameters of the procedures).</summary>
        public const int PasswordMaxLength = 40;

        /// <summary>The longest client address kept in the login history (an IPv6 address is at most 45 characters; ParishAcutis.UserLoginHistory.IpAddress nvarchar(45)).</summary>
        public const int IpAddressMaxLength = 45;

        /// <summary>The longest browser text kept in the login history (ParishAcutis.UserLoginHistory.Browser nvarchar(300)).</summary>
        public const int BrowserMaxLength = 300;

        /// <summary>A new password has a lower-case letter, an upper-case letter, a digit and a special character.</summary>
        public const string PasswordPattern = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z\d]).+$";
    }
}
