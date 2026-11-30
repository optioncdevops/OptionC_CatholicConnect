namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// Field limits and formats of the organisation form of the Acutis portal. The organisation and its first Admin account live in optionccom_ed and the Admin signs in to
    /// Donor, so the values are Donor's (OrganizationLimits, AuthenticationLimits and ProfileLimits of the Donor service: the column sizes of dbo.Organizations and Donor's
    /// password rule), not the Acutis account rules. The validator uses them; the frontend validator mirrors them.
    /// </summary>
    public static class OrganizationLimits
    {
        /// <summary>The longest organisation name (dbo.Organizations.OrganizationName, the procedure parameter).</summary>
        public const int NameMaxLength = 250;

        /// <summary>The longest street address (dbo.Organizations.OrgAddress).</summary>
        public const int AddressMaxLength = 300;

        /// <summary>The longest city (dbo.Organizations.OrgCity).</summary>
        public const int CityMaxLength = 100;

        /// <summary>The length of a state abbreviation (dbo.States_Full.StateAbbr).</summary>
        public const int StateLength = 2;

        /// <summary>The size of the state parameter of the procedure (varchar(50)); the form sends a two-letter abbreviation.</summary>
        public const int StateParameterLength = 50;

        /// <summary>The longest country name (dbo.Organizations.OrgCountry).</summary>
        public const int CountryMaxLength = 50;

        /// <summary>The size of the phone, fax and zip code parameters of the procedure (varchar(20)).</summary>
        public const int PhoneColumnLength = 20;

        /// <summary>The longest e-mail (dbo.Organizations.SchoolEMail).</summary>
        public const int EmailMaxLength = 50;

        /// <summary>The shortest password of the first Admin account (Donor's rule).</summary>
        public const int PasswordMinLength = 8;

        /// <summary>The longest password of the first Admin account (Donor's rule, the procedure parameter).</summary>
        public const int PasswordMaxLength = 50;

        /// <summary>The shortest list of access rights saved in one call.</summary>
        public const int AccessItemsMin = 1;

        /// <summary>The longest stored logo file name (dbo.Organizations.Logo, varchar(100)).</summary>
        public const int LogoFileNameLength = 100;

        /// <summary>The largest logo the upload accepts: 1 MB (the Acutis portal's logo rule).</summary>
        public const int LogoMaxBytes = 1_048_576;

        /// <summary>The longest list of access rights saved in one call (one page of the access-rights screen).</summary>
        public const int AccessItemsMax = 100;

        /// <summary>A password has a lower-case letter, an upper-case letter, a digit and one of !@#$%&amp; (Donor's rule).</summary>
        public const string PasswordPattern = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[!@#$%&]).+$";

        /// <summary>An e-mail address (Donor's rule).</summary>
        public const string EmailPattern = @"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$";

        /// <summary>A city holds no digit (Donor's rule).</summary>
        public const string NoDigitsPattern = @"^[^0-9]*$";

        /// <summary>A phone or fax number is 10 digits (Donor's rule).</summary>
        public const string PhonePattern = @"^\d{10}$";

        /// <summary>A US zip code: 5 digits or ZIP+4 (Donor's rule).</summary>
        public const string ZipCodePattern = @"^\d{5}(-\d{4})?$";
    }
}
