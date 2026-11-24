namespace CatholicConnect.Event.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the contact directory (decision P7-9), shared by the validators and the repository; they equal the column sizes of script 100.
    /// </summary>
    public static class ContactLimits
    {
        /// <summary>The longest first or last name.</summary>
        public const int NameMaxLength = 50;

        /// <summary>The characters a name may hold: letters, spaces, apostrophes, hyphens and dots.</summary>
        public const string NamePattern = @"^[\p{L} .'\-]*$";

        /// <summary>The longest company or individual name.</summary>
        public const int CompanyMaxLength = 50;

        /// <summary>The longest job title.</summary>
        public const int JobTitleMaxLength = 50;

        /// <summary>The longest e-mail address.</summary>
        public const int EmailMaxLength = 255;

        /// <summary>The longest phone number as typed.</summary>
        public const int PhoneMaxLength = 20;

        /// <summary>The characters a phone number may hold: digits, spaces, parentheses, hyphens, dots and a leading plus.</summary>
        public const string PhonePattern = @"^\+?[0-9 ().\-]+$";

        /// <summary>The fewest digits of a phone number.</summary>
        public const int PhoneDigitsMin = 10;

        /// <summary>The most digits of a phone number.</summary>
        public const int PhoneDigitsMax = 15;

        /// <summary>The longest notes of a contact.</summary>
        public const int NotesMaxLength = 500;

        /// <summary>The most contacts that can be picked for one event (Event.usp_Contact_Manage ActionId 11).</summary>
        public const int EventContactsMax = 50;

        /// <summary>The longest comma separated list of contact ids: 50 ids of at most 10 digits and the commas.</summary>
        public const int EventContactIdsMaxLength = 600;
    }
}
