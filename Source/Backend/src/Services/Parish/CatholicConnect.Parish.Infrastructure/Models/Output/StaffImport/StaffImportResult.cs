namespace CatholicConnect.Parish.Infrastructure.Models.Output.StaffImport
{
    /// <summary>
    /// The pending staff upload of the parish with its row counts (action 4 of Parish.usp_StaffImport_Manage, also the answer of a stage).
    /// </summary>
    public class StaffImportSummaryResult: ImportBatchResult
    {
        /// <summary>Gets or sets the number of staged rows.</summary>
        public int TotalRows { get; set; }

        /// <summary>Gets or sets the number of staged rows with an error (not imported by a confirm).</summary>
        public int ErrorRows { get; set; }
    }

    /// <summary>
    /// One pending row of the Staff sheet: the person columns, the mission parish and the address as typed, and the errors.
    /// </summary>
    public class StaffImportRowResult: ImportPersonRowResult
    {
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
    /// The outcome of a staff confirm: the ImportCommitStatus and the numbers of staff members saved and of rows skipped (rows with an error).
    /// </summary>
    public class StaffImportCommitResult: ImportCommitResult
    {
        /// <summary>Gets or sets the number of staff members saved.</summary>
        public int Imported { get; set; }

        /// <summary>Gets or sets the number of rows not saved.</summary>
        public int Skipped { get; set; }
    }

    /// <summary>
    /// The rules a staged staff row can fail: the bits of Parish.StaffImportRow.ErrorFlags (script 075 header). The values are fixed by the procedure.
    /// </summary>
    [Flags]
    public enum StaffImportErrors: long
    {
        /// <summary>No error.</summary>
        None = 0,

        /// <summary>The staff code is required (the parish types its codes).</summary>
        CodeRequired = 1L << 0,

        /// <summary>The staff code is longer than 20 characters.</summary>
        CodeTooLong = 1L << 1,

        /// <summary>The staff code is on another row of the file or used by a staff member of the parish.</summary>
        CodeExists = 1L << 2,

        /// <summary>The first name is required.</summary>
        FirstNameRequired = 1L << 3,

        /// <summary>The last name is required.</summary>
        LastNameRequired = 1L << 4,

        /// <summary>A first, middle or last name is longer than 100 characters.</summary>
        NameTooLong = 1L << 5,

        /// <summary>The prefix is not in the list.</summary>
        PrefixUnknown = 1L << 6,

        /// <summary>The gender is not Male or Female.</summary>
        GenderRequired = 1L << 7,

        /// <summary>The date of birth is required.</summary>
        DateOfBirthRequired = 1L << 8,

        /// <summary>The date of birth is not a yyyy-MM-dd date.</summary>
        DateOfBirthInvalid = 1L << 9,

        /// <summary>The date of birth is in the future.</summary>
        DateOfBirthInFuture = 1L << 10,

        /// <summary>The blood group is required.</summary>
        BloodGroupRequired = 1L << 11,

        /// <summary>The blood group is not in the list.</summary>
        BloodGroupUnknown = 1L << 12,

        /// <summary>The mission parish is not a mission parish of the parish.</summary>
        MissionParishUnknown = 1L << 13,

        /// <summary>The mobile number is required.</summary>
        MobileRequired = 1L << 14,

        /// <summary>The mobile number is not valid.</summary>
        MobileInvalid = 1L << 15,

        /// <summary>The contact e-mail is not valid.</summary>
        EmailInvalid = 1L << 16,

        /// <summary>Address line 1 is required.</summary>
        AddressRequired = 1L << 17,

        /// <summary>An address line is longer than 150 characters.</summary>
        AddressTooLong = 1L << 18,

        /// <summary>The city is required.</summary>
        CityRequired = 1L << 19,

        /// <summary>The city is longer than 50 characters.</summary>
        CityTooLong = 1L << 20,

        /// <summary>The country is required.</summary>
        CountryRequired = 1L << 21,

        /// <summary>The country is not in the list.</summary>
        CountryUnknown = 1L << 22,

        /// <summary>The state is required for the country.</summary>
        StateRequired = 1L << 23,

        /// <summary>The state is not a state of the country.</summary>
        StateUnknown = 1L << 24,

        /// <summary>The zip code is required.</summary>
        ZipRequired = 1L << 25,

        /// <summary>The zip code is longer than 20 characters.</summary>
        ZipTooLong = 1L << 26,

        /// <summary>The zip code is not in the United States format.</summary>
        ZipInvalidUnitedStates = 1L << 27,

        /// <summary>The sign-in e-mail is required.</summary>
        LoginEmailRequired = 1L << 28,

        /// <summary>The sign-in e-mail is not valid.</summary>
        LoginEmailInvalid = 1L << 29,

        /// <summary>The sign-in e-mail is on another row of the file or used by a live account.</summary>
        LoginEmailExists = 1L << 30,

        /// <summary>The password is required.</summary>
        PasswordRequired = 1L << 31,

        /// <summary>The password is outside the policy.</summary>
        PasswordInvalid = 1L << 32
    }
}
