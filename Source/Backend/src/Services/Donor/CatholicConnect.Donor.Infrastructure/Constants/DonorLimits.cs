namespace CatholicConnect.Donor.Infrastructure.Constants
{
    /// <summary>
    /// Field limits of the sign-in, password and sign-up inputs of the Donor app, shared by the validators and the repositories (parameter
    /// sizes). They equal the columns of the reused legacy table dbo.UserDetails (Email, FirstName and LastName are varchar(50)) and the
    /// legacy password rule (8 to 50 characters with an upper-case letter, a lower-case letter, a digit and one of !@#$%&amp;, legacy
    /// change-password.js; dbo.usp_Password_Encrypt takes nvarchar(50) in optionccom_ed).
    /// </summary>
    public static class AuthenticationLimits
    {
        /// <summary>The longest e-mail address (dbo.UserDetails.Email varchar(50)).</summary>
        public const int EmailMaxLength = 50;

        /// <summary>The shortest new password.</summary>
        public const int PasswordMinLength = 8;

        /// <summary>The longest password (the legacy limit and the parameter size of the procedures).</summary>
        public const int PasswordMaxLength = 50;

        /// <summary>The longest first or last name (dbo.UserDetails.FirstName and LastName varchar(50)).</summary>
        public const int NameMaxLength = 50;

        /// <summary>The strength rule of a new password: a lower-case letter, an upper-case letter, a digit and one of !@#$%&amp;.</summary>
        public const string PasswordPattern = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[!@#$%&]).+$";
    }

    /// <summary>
    /// Limits of the forgot / reset password flow, passed to Donor.usp_PasswordReset_Manage so the rule is written once, here.
    /// </summary>
    public static class PasswordResetLimits
    {
        /// <summary>The number of random bytes of a reset token (64 hexadecimal characters).</summary>
        public const int TokenByteLength = 32;

        /// <summary>Minutes a reset link stays valid: 24 hours, as the legacy.</summary>
        public const int ExpiryMinutes = 1440;

        /// <summary>The most reset requests one account may make in WindowMinutes.</summary>
        public const int MaxRequests = 3;

        /// <summary>The window of the rate limit, in minutes.</summary>
        public const int WindowMinutes = 15;

        /// <summary>The longest token accepted from a reset link.</summary>
        public const int TokenMaxLength = 256;

        /// <summary>The length of the SHA-256 hash of a token in hexadecimal (Access.PasswordResetRequests.TokenHash char(64)).</summary>
        public const int TokenHashLength = 64;
    }
}
