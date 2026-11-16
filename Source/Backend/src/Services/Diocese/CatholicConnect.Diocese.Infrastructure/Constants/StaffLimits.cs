namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// Limits and fixed ids of the staff of a diocese: the column sizes of Diocese.Staff, Diocese.Person and dbo.UserDetails that the validators and the repository use, and the ids of
    /// the global roles. The API validator mirrors the database; the frontend mirrors the validator.
    /// </summary>
    public static class StaffLimits
    {
        /// <summary>The id of the global Staff role (dbo.Role).</summary>
        public const int StaffRoleId = 7;

        /// <summary>The id of the Admin role, which this page never gives (administrators are managed from User Rights).</summary>
        public const int AdminRoleId = 1;

        /// <summary>The most roles one staff member may hold in one save.</summary>
        public const int MaxRoles = 20;

        /// <summary>The longest staff code (Diocese.Staff.Code).</summary>
        public const int CodeMaxLength = 15;

        /// <summary>The longest first or last name (dbo.UserDetails).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The longest middle name (Diocese.Person.MiddleName).</summary>
        public const int MiddleNameMaxLength = 50;

        /// <summary>The longest e-mail address (login and contact).</summary>
        public const int EmailMaxLength = 255;

        /// <summary>The longest mobile number.</summary>
        public const int MobileMaxLength = 20;

        /// <summary>The longest address line.</summary>
        public const int AddressMaxLength = 255;

        /// <summary>The longest city.</summary>
        public const int CityMaxLength = 100;

        /// <summary>The longest zip code.</summary>
        public const int ZipCodeMaxLength = 10;

        /// <summary>The longest stored image file name.</summary>
        public const int StoredFileNameMaxLength = 260;

        /// <summary>The largest photo accepted, in bytes (1 MB).</summary>
        public const int ImageMaxBytes = 1_048_576;
    }
}
