namespace CatholicConnect.Event.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the staff users of an organisation (phase 12), shared by the validators and the repository; the lengths equal the columns of dbo.UserDetails on
    /// optionccom_ed (FirstName, LastName and Email varchar(50)). The name and phone rules are those of the contact directory (ContactLimits), the password rule is the
    /// one of the sign-in forms (AuthenticationLimits). The frontend validator mirrors these values.
    /// </summary>
    public static class UserLimits
    {
        /// <summary>The longest first or last name (dbo.UserDetails.FirstName and LastName).</summary>
        public const int NameMaxLength = 50;

        /// <summary>The characters a name may hold: letters, spaces, apostrophes, hyphens and dots.</summary>
        public const string NamePattern = ContactLimits.NamePattern;

        /// <summary>The longest e-mail address (dbo.UserDetails.Email is varchar(50)).</summary>
        public const int EmailMaxLength = 50;

        /// <summary>The longest phone number as typed.</summary>
        public const int PhoneMaxLength = ContactLimits.PhoneMaxLength;

        /// <summary>The characters a phone number may hold: digits, spaces, parentheses, hyphens, dots and a leading plus.</summary>
        public const string PhonePattern = ContactLimits.PhonePattern;

        /// <summary>The fewest digits of a phone number.</summary>
        public const int PhoneDigitsMin = ContactLimits.PhoneDigitsMin;

        /// <summary>The most digits of a phone number.</summary>
        public const int PhoneDigitsMax = ContactLimits.PhoneDigitsMax;

        /// <summary>The fewest characters of a password.</summary>
        public const int PasswordMinLength = AuthenticationLimits.PasswordMinLength;

        /// <summary>The most characters of a password.</summary>
        public const int PasswordMaxLength = AuthenticationLimits.PasswordMaxLength;

        /// <summary>A password needs a lower-case letter, an upper-case letter, a digit and a character that is none of these.</summary>
        public const string PasswordPattern = AuthenticationLimits.PasswordPattern;
    }
}
