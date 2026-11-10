namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the sign-in and password fields of the Acutis portal. They equal the column types of dbo.UserAccount and the rules the
    /// frontend schema mirrors (the validator is authoritative).
    /// </summary>
    public static class AuthenticationLimits
    {
        /// <summary>The longest e-mail address (dbo.UserAccount.Email nvarchar(255)).</summary>
        public const int EmailMaxLength = 255;

        /// <summary>The shortest password a user may set.</summary>
        public const int PasswordMinLength = 8;

        /// <summary>The longest password a user may type.</summary>
        public const int PasswordMaxLength = 40;

        /// <summary>The longest password hash (dbo.UserAccount.PasswordHash varchar(200)).</summary>
        public const int PasswordHashMaxLength = 200;

        /// <summary>A new password has a lower-case letter, an upper-case letter, a digit and a special character.</summary>
        public const string PasswordPattern = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z\d]).+$";
    }
}
