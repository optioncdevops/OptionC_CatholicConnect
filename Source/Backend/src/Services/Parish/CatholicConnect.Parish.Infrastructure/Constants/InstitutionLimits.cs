namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the Institution form (phase 4 step C). The lengths equal the Parish.Institution columns (script 074); the validators and the parameter sizes
    /// both use them.
    /// </summary>
    public static class InstitutionLimits
    {
        /// <summary>The longest institution code (nvarchar(20)).</summary>
        public const int CodeMaxLength = 20;

        /// <summary>The longest institution name (nvarchar(200)).</summary>
        public const int NameMaxLength = 200;

        /// <summary>The longest motto (nvarchar(200)).</summary>
        public const int MottoMaxLength = 200;

        /// <summary>The longest vision or mission (nvarchar(500)).</summary>
        public const int StatementMaxLength = 500;

        /// <summary>The longest address line (nvarchar(255)).</summary>
        public const int AddressMaxLength = 255;

        /// <summary>The longest city (nvarchar(100)).</summary>
        public const int CityMaxLength = 100;

        /// <summary>The longest zip code (nvarchar(20)).</summary>
        public const int ZipMaxLength = 20;

        /// <summary>The longest mobile or landline number (nvarchar(20)).</summary>
        public const int PhoneMaxLength = 20;

        /// <summary>The longest e-mail address or website (nvarchar(255)).</summary>
        public const int EmailMaxLength = 255;

        /// <summary>The longest notes text kept by the validator (the column is nvarchar(max)).</summary>
        public const int NotesMaxLength = 4000;
    }

    /// <summary>
    /// The kinds of person an institution office bearer can be (dbo.Role ids, Parish.InstitutionMember.PersonType; the legacy "Member Type" list).
    /// </summary>
    public static class InstitutionPersonType
    {
        /// <summary>A pastor of the diocese (dbo.UserDetails holding role 6).</summary>
        public const int Pastor = 6;

        /// <summary>A religious man of the parish (dbo.ReligiousPerson role 8).</summary>
        public const int ReligiousMan = 8;

        /// <summary>A religious woman of the parish (dbo.ReligiousPerson role 9).</summary>
        public const int ReligiousWoman = 9;

        /// <summary>A member of the parish (Parish.Member).</summary>
        public const int Member = 10;

        /// <summary>Gets every valid person type.</summary>
        public static IReadOnlyList<int> All { get; } = [Pastor, ReligiousMan, ReligiousWoman, Member];
    }
}
