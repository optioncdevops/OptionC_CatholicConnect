namespace CatholicConnect.Institution.Infrastructure.Constants
{
    /// <summary>
    /// Field limits and formats of the sign-in forms of the Institution portal. The lengths equal the columns of dbo.UserDetails and the parameters of the
    /// Institution procedures (scripts 658 to 660); the password rule is the rule of every portal. The frontend validator mirrors these values. They live in the
    /// Infrastructure project because the validators (API) and the parameter sizes of the repositories both use them.
    /// </summary>
    public static class AuthenticationLimits
    {
        /// <summary>Maximum length of an e-mail address (dbo.UserDetails.Email).</summary>
        public const int EmailMaxLength = 255;

        /// <summary>Minimum length of a new password.</summary>
        public const int PasswordMinLength = 8;

        /// <summary>Maximum length of a password (the nvarchar(40) password parameters of the procedures).</summary>
        public const int PasswordMaxLength = 40;

        /// <summary>A new password needs a lower-case letter, an upper-case letter, a digit and a character that is none of these.</summary>
        public const string PasswordPattern = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z\d]).+$";

        /// <summary>The longest first or last name of an account (dbo.UserDetails.FirstName / LastName).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The longest launch code the API accepts from the CFR launch URL (the Diocese rule).</summary>
        public const int LaunchCodeMaxLength = 200;

        /// <summary>The longest entity-type hint of the CFR launch URL (the Diocese rule).</summary>
        public const int LaunchEntityTypeMaxLength = 20;
    }
}
