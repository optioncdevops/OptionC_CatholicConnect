namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The fixed catalog of the data keys a personalised PDF form may be pre-filled with (phase DC3, B): the key stored in Parish.DocumentFieldMap.DataKey and
    /// its label shown in the field map editor. The values come only from the signed-in user's own member, family and parish rows
    /// (Parish.usp_DocumentCenter_Manage ActionId 11); a key that is not in this catalog is refused by the validator.
    /// </summary>
    public static class DocumentPersonalisationKeys
    {
        /// <summary>The member's first name.</summary>
        public const string MemberFirstName = "MemberFirstName";

        /// <summary>The member's last name.</summary>
        public const string MemberLastName = "MemberLastName";

        /// <summary>The member's first and last name.</summary>
        public const string MemberFullName = "MemberFullName";

        /// <summary>The member's date of birth (dd/MM/yyyy, ConversionHelper.FormatDate).</summary>
        public const string MemberDateOfBirth = "MemberDateOfBirth";

        /// <summary>The member's gender (Male or Female).</summary>
        public const string MemberGender = "MemberGender";

        /// <summary>The member's e-mail address.</summary>
        public const string MemberEmail = "MemberEmail";

        /// <summary>The member's mobile number.</summary>
        public const string MemberMobile = "MemberMobile";

        /// <summary>The name of the member's family.</summary>
        public const string FamilyName = "FamilyName";

        /// <summary>The code of the member's family.</summary>
        public const string FamilyCode = "FamilyCode";

        /// <summary>The address lines of the family.</summary>
        public const string AddressLine = "AddressLine";

        /// <summary>The city of the family.</summary>
        public const string City = "City";

        /// <summary>The state of the family.</summary>
        public const string State = "State";

        /// <summary>The zip code of the family.</summary>
        public const string ZipCode = "ZipCode";

        /// <summary>The name of the parish.</summary>
        public const string ParishName = "ParishName";

        /// <summary>The day the form is opened (the server's UTC day, dd/MM/yyyy, ConversionHelper.FormatDate).</summary>
        public const string TodayDate = "TodayDate";

        /// <summary>Gets every key with its label, in the order the editor lists them.</summary>
        public static IReadOnlyList<KeyValuePair<string, string>> All { get; } =
        [
            new(MemberFirstName, "Member First Name"),
            new(MemberLastName, "Member Last Name"),
            new(MemberFullName, "Member Full Name"),
            new(MemberDateOfBirth, "Member Date Of Birth"),
            new(MemberGender, "Member Gender"),
            new(MemberEmail, "Member Email"),
            new(MemberMobile, "Member Mobile"),
            new(FamilyName, "Family Name"),
            new(FamilyCode, "Family Code"),
            new(AddressLine, "Address Line"),
            new(City, "City"),
            new(State, "State"),
            new(ZipCode, "Zip Code"),
            new(ParishName, "Parish Name"),
            new(TodayDate, "Today's Date")
        ];
    }
}
