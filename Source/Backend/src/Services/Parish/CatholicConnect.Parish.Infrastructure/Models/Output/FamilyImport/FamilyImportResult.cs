namespace CatholicConnect.Parish.Infrastructure.Models.Output.FamilyImport
{
    /// <summary>
    /// The pending families and members upload of the parish with its counts (action 4 of Parish.usp_FamilyImport_Manage, also the answer of a stage).
    /// </summary>
    public class FamilyImportSummaryResult: ImportBatchResult
    {
        /// <summary>Gets or sets the number of staged family rows.</summary>
        public int TotalFamilies { get; set; }

        /// <summary>Gets or sets the number of family rows with an error (their families are not imported).</summary>
        public int FamilyErrorRows { get; set; }

        /// <summary>Gets or sets the number of staged member rows.</summary>
        public int TotalMembers { get; set; }

        /// <summary>Gets or sets the number of member rows with an error, including the members of a family that is not imported.</summary>
        public int MemberErrorRows { get; set; }
    }

    /// <summary>
    /// One pending row of the Families sheet as typed, with its errors.
    /// </summary>
    public class FamilyImportFamilyRowResult: ImportRowResult
    {
        /// <summary>Gets or sets the family ref.</summary>
        public string? FamilyRef { get; set; }

        /// <summary>Gets or sets the family code as typed.</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the family name.</summary>
        public string? Name { get; set; }

        /// <summary>Gets or sets the home phone.</summary>
        public string? HomePhone { get; set; }

        /// <summary>Gets or sets the family e-mail.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the mission parish as typed.</summary>
        public string? MissionParish { get; set; }

        /// <summary>Gets or sets address line 1.</summary>
        public string? AddressLine1 { get; set; }

        /// <summary>Gets or sets address line 2.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the state as typed.</summary>
        public string? State { get; set; }

        /// <summary>Gets or sets the zip code.</summary>
        public string? ZipCode { get; set; }

        /// <summary>Gets or sets the country as typed.</summary>
        public string? Country { get; set; }
    }

    /// <summary>
    /// One pending row of the Members sheet as typed, with its errors.
    /// </summary>
    public class FamilyImportMemberRowResult: ImportPersonRowResult
    {
        /// <summary>Gets or sets the family ref of the member's family.</summary>
        public string? FamilyRef { get; set; }

        /// <summary>Gets or sets the head flag as typed.</summary>
        public string? IsHead { get; set; }

        /// <summary>Gets or sets the Hispanic flag as typed.</summary>
        public string? Hispanic { get; set; }

        /// <summary>Gets or sets the ethnicity as typed.</summary>
        public string? Ethnicity { get; set; }

        /// <summary>Gets or sets the relationship as typed.</summary>
        public string? Relationship { get; set; }

        /// <summary>Gets or sets the marital status as typed.</summary>
        public string? MaritalStatus { get; set; }

        /// <summary>Gets or sets the sign-in access flag as typed.</summary>
        public string? SignInAccess { get; set; }
    }

    /// <summary>
    /// The lists of the families and members template: those of every import plus the ethnicities and the relationship types.
    /// </summary>
    public class FamilyImportOptionsResult: ImportOptionsResult
    {
        /// <summary>Gets or sets the active ethnicities.</summary>
        public IReadOnlyList<LookupResult> Ethnicities { get; set; } = [];

        /// <summary>Gets or sets the active relationship types.</summary>
        public IReadOnlyList<LookupResult> RelationshipTypes { get; set; } = [];
    }

    /// <summary>
    /// The outcome of a families confirm: the ImportCommitStatus and the numbers of families and members saved and skipped.
    /// </summary>
    public class FamilyImportCommitResult: ImportCommitResult
    {
        /// <summary>Gets or sets the number of families saved.</summary>
        public int ImportedFamilies { get; set; }

        /// <summary>Gets or sets the number of members saved.</summary>
        public int ImportedMembers { get; set; }

        /// <summary>Gets or sets the number of family rows not saved.</summary>
        public int SkippedFamilies { get; set; }

        /// <summary>Gets or sets the number of member rows not saved.</summary>
        public int SkippedMembers { get; set; }
    }

    /// <summary>
    /// The rules a staged family row can fail: the bits of Parish.FamilyImportFamily.ErrorFlags (script 075 header). The values are fixed by the procedure.
    /// </summary>
    [Flags]
    public enum FamilyImportErrors: long
    {
        /// <summary>No error.</summary>
        None = 0,

        /// <summary>The family ref is required.</summary>
        FamilyRefRequired = 1L << 0,

        /// <summary>The family ref is longer than 50 characters.</summary>
        FamilyRefTooLong = 1L << 1,

        /// <summary>The family ref is on another family row of the file.</summary>
        FamilyRefRepeated = 1L << 2,

        /// <summary>The family code is required (the parish types its codes).</summary>
        CodeRequired = 1L << 3,

        /// <summary>The family code is longer than 20 characters.</summary>
        CodeTooLong = 1L << 4,

        /// <summary>The family code is on another row of the file or used by a family of the parish.</summary>
        CodeExists = 1L << 5,

        /// <summary>The family name is required.</summary>
        NameRequired = 1L << 6,

        /// <summary>The family name is longer than 100 characters.</summary>
        NameTooLong = 1L << 7,

        /// <summary>The home phone is required.</summary>
        HomePhoneRequired = 1L << 8,

        /// <summary>The home phone is not valid.</summary>
        HomePhoneInvalid = 1L << 9,

        /// <summary>The family e-mail is required.</summary>
        EmailRequired = 1L << 10,

        /// <summary>The family e-mail is not valid.</summary>
        EmailInvalid = 1L << 11,

        /// <summary>The family e-mail is on another row of the file or used by a live family.</summary>
        EmailExists = 1L << 12,

        /// <summary>The mission parish is not a mission parish of the parish.</summary>
        MissionParishUnknown = 1L << 13,

        /// <summary>Address line 1 is required.</summary>
        AddressRequired = 1L << 14,

        /// <summary>An address line is longer than 255 characters.</summary>
        AddressTooLong = 1L << 15,

        /// <summary>The city is required.</summary>
        CityRequired = 1L << 16,

        /// <summary>The city is longer than 100 characters.</summary>
        CityTooLong = 1L << 17,

        /// <summary>The country is required.</summary>
        CountryRequired = 1L << 18,

        /// <summary>The country is not in the list.</summary>
        CountryUnknown = 1L << 19,

        /// <summary>The state is required for the country.</summary>
        StateRequired = 1L << 20,

        /// <summary>The state is not a state of the country.</summary>
        StateUnknown = 1L << 21,

        /// <summary>The zip code is required.</summary>
        ZipRequired = 1L << 22,

        /// <summary>The zip code is longer than 10 characters.</summary>
        ZipTooLong = 1L << 23,

        /// <summary>The zip code is not in the United States format.</summary>
        ZipInvalidUnitedStates = 1L << 24,

        /// <summary>No member row names the family.</summary>
        NoMember = 1L << 25,

        /// <summary>More than 50 member rows name the family.</summary>
        TooManyMembers = 1L << 26,

        /// <summary>More than one member of the family is marked as the head.</summary>
        MoreThanOneHead = 1L << 27,

        /// <summary>A member row of the family has an error.</summary>
        MemberHasError = 1L << 28
    }

    /// <summary>
    /// The rules a staged member row can fail: the bits of Parish.FamilyImportMember.ErrorFlags (script 075 header). The values are fixed by the procedure.
    /// </summary>
    [Flags]
    public enum MemberImportErrors: long
    {
        /// <summary>No error.</summary>
        None = 0,

        /// <summary>The family ref is required.</summary>
        FamilyRefRequired = 1L << 0,

        /// <summary>No family row has the family ref.</summary>
        FamilyRefUnknown = 1L << 1,

        /// <summary>The member code is required (the parish types its codes).</summary>
        CodeRequired = 1L << 2,

        /// <summary>The member code is longer than 20 characters.</summary>
        CodeTooLong = 1L << 3,

        /// <summary>The member code is on another row of the file or used by a member of the parish.</summary>
        CodeExists = 1L << 4,

        /// <summary>Is Head, Hispanic or Sign-In Access is not Yes or No.</summary>
        YesNoInvalid = 1L << 5,

        /// <summary>The prefix is not in the list.</summary>
        PrefixUnknown = 1L << 6,

        /// <summary>The first name is required.</summary>
        FirstNameRequired = 1L << 7,

        /// <summary>The last name is required.</summary>
        LastNameRequired = 1L << 8,

        /// <summary>A first, middle or last name is longer than 100 characters.</summary>
        NameTooLong = 1L << 9,

        /// <summary>The date of birth is required.</summary>
        DateOfBirthRequired = 1L << 10,

        /// <summary>The date of birth is not a yyyy-MM-dd date.</summary>
        DateOfBirthInvalid = 1L << 11,

        /// <summary>The date of birth is in the future.</summary>
        DateOfBirthInFuture = 1L << 12,

        /// <summary>The gender is not Male or Female.</summary>
        GenderRequired = 1L << 13,

        /// <summary>The ethnicity is required.</summary>
        EthnicityRequired = 1L << 14,

        /// <summary>The ethnicity is not in the list.</summary>
        EthnicityUnknown = 1L << 15,

        /// <summary>The relationship is required.</summary>
        RelationshipRequired = 1L << 16,

        /// <summary>The relationship is not in the list.</summary>
        RelationshipUnknown = 1L << 17,

        /// <summary>The contact e-mail is not valid.</summary>
        EmailInvalid = 1L << 18,

        /// <summary>The mobile number is required.</summary>
        MobileRequired = 1L << 19,

        /// <summary>The mobile number is not valid.</summary>
        MobileInvalid = 1L << 20,

        /// <summary>The blood group is required.</summary>
        BloodGroupRequired = 1L << 21,

        /// <summary>The blood group is not in the list.</summary>
        BloodGroupUnknown = 1L << 22,

        /// <summary>The marital status is not Single or Married.</summary>
        MaritalStatusInvalid = 1L << 23,

        /// <summary>Sign-in access needs the sign-in e-mail and the password.</summary>
        SignInDataRequired = 1L << 24,

        /// <summary>The sign-in e-mail is not valid.</summary>
        LoginEmailInvalid = 1L << 25,

        /// <summary>The sign-in e-mail is on another row of the file or used by a live account.</summary>
        LoginEmailExists = 1L << 26,

        /// <summary>The password is outside the policy.</summary>
        PasswordInvalid = 1L << 27,

        /// <summary>The family of the member, or another member of it, has an error (the family is imported whole or not at all).</summary>
        FamilyHasError = 1L << 28,

        /// <summary>Sign-in access is given to a member under 18.</summary>
        SignInUnderAge = 1L << 29
    }
}
