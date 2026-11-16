namespace CatholicConnect.Parish.Application.Constants
{
    /// <summary>
    /// The words of the yes / no and choice columns of the import templates: the drop-down texts the user picks and the texts script 075 accepts.
    /// </summary>
    public static class ImportChoices
    {
        /// <summary>Gender 0.</summary>
        public const string Male = "Male";

        /// <summary>Gender 1.</summary>
        public const string Female = "Female";

        /// <summary>A yes / no column set.</summary>
        public const string Yes = "Yes";

        /// <summary>A yes / no column not set.</summary>
        public const string No = "No";

        /// <summary>Marital status 1.</summary>
        public const string Single = "Single";

        /// <summary>Marital status 2.</summary>
        public const string Married = "Married";

        /// <summary>The genders, in the order of the drop-down.</summary>
        public static IReadOnlyList<string> Genders { get; } = [Male, Female];

        /// <summary>The yes / no words, in the order of the drop-down.</summary>
        public static IReadOnlyList<string> YesNo { get; } = [Yes, No];

        /// <summary>The marital statuses, in the order of the drop-down.</summary>
        public static IReadOnlyList<string> MaritalStatuses { get; } = [Single, Married];
    }

    /// <summary>
    /// The staff import template (legacy Staff.xlsx, phase 4 step D): the sheet, its headers (the reader checks them) and the mapping of a read row to the row the
    /// procedure stages. A header ending with " *" is required; the Staff Id column is read only when the parish types its codes. Date Of Birth and Blood Group
    /// are new (Parish.Staff needs them); the sign-in e-mail replaces the legacy "User Name".
    /// </summary>
    public static class StaffImportTemplate
    {
        /// <summary>The name of the import in the log texts.</summary>
        public const string LogName = "staff";

        /// <summary>The sheet name.</summary>
        public const string SheetName = "Staff";

        /// <summary>Header of the staff code.</summary>
        public const string Code = "Staff Id";

        /// <summary>Header of the prefix.</summary>
        public const string Prefix = "Prefix";

        /// <summary>Header of the first name.</summary>
        public const string FirstName = "First Name *";

        /// <summary>Header of the middle name.</summary>
        public const string MiddleName = "Middle Name";

        /// <summary>Header of the last name.</summary>
        public const string LastName = "Last Name *";

        /// <summary>Header of the gender.</summary>
        public const string Gender = "Gender *";

        /// <summary>Header of the date of birth.</summary>
        public const string DateOfBirth = "Date Of Birth *";

        /// <summary>Header of the blood group.</summary>
        public const string BloodGroup = "Blood Group *";

        /// <summary>Header of the mission parish.</summary>
        public const string MissionParish = "Mission Parish";

        /// <summary>Header of the mobile number.</summary>
        public const string Mobile = "Mobile Number *";

        /// <summary>Header of the contact e-mail.</summary>
        public const string Email = "Email";

        /// <summary>Header of address line 1.</summary>
        public const string AddressLine1 = "Address Line 1 *";

        /// <summary>Header of address line 2.</summary>
        public const string AddressLine2 = "Address Line 2";

        /// <summary>Header of the city.</summary>
        public const string City = "City *";

        /// <summary>Header of the state (required for a country with states).</summary>
        public const string State = "State";

        /// <summary>Header of the zip code.</summary>
        public const string ZipCode = "Zip Code *";

        /// <summary>Header of the country.</summary>
        public const string Country = "Country *";

        /// <summary>Header of the sign-in e-mail.</summary>
        public const string LoginEmail = "Sign-In Email *";

        /// <summary>Header of the password.</summary>
        public const string Password = "Password *";

        /// <summary>
        /// Returns the sheet of the template with the drop-down lists of the parish.
        /// </summary>
        /// <param name="options">The lists of the parish.</param>
        /// <returns>The sheet definitions.</returns>
        public static IReadOnlyList<ExcelSheetDefinition> Sheets(ImportOptionsResult options)
        {
            ArgumentNullException.ThrowIfNull(options);
            return
            [
                new ExcelSheetDefinition
                {
                    Name = SheetName,
                    DataRows = ImportLimits.StaffMaxRows,
                    Columns =
                    [
                        new ExcelColumnDefinition { Header = Code },
                        new ExcelColumnDefinition { Header = Prefix, Choices = [.. options.Prefixes.Select(item => item.Name)] },
                        new ExcelColumnDefinition { Header = FirstName },
                        new ExcelColumnDefinition { Header = MiddleName },
                        new ExcelColumnDefinition { Header = LastName },
                        new ExcelColumnDefinition { Header = Gender, Choices = ImportChoices.Genders },
                        new ExcelColumnDefinition { Header = DateOfBirth, IsDate = true },
                        new ExcelColumnDefinition { Header = BloodGroup, Choices = [.. options.BloodGroups.Select(item => item.Name)] },
                        new ExcelColumnDefinition { Header = MissionParish, Choices = [.. options.MissionParishes.Select(item => item.Name)] },
                        new ExcelColumnDefinition { Header = Mobile },
                        new ExcelColumnDefinition { Header = Email },
                        new ExcelColumnDefinition { Header = AddressLine1 },
                        new ExcelColumnDefinition { Header = AddressLine2 },
                        new ExcelColumnDefinition { Header = City },
                        new ExcelColumnDefinition { Header = State, Choices = [.. options.States.Select(item => item.Name)] },
                        new ExcelColumnDefinition { Header = ZipCode },
                        new ExcelColumnDefinition { Header = Country, Choices = [.. options.Countries.Select(item => item.Name)] },
                        new ExcelColumnDefinition { Header = LoginEmail },
                        new ExcelColumnDefinition { Header = Password, KeepSpaces = true }
                    ]
                }
            ];
        }

        /// <summary>
        /// Returns the sheet of the template as the reader checks it (the headers and how each cell is read; no lists).
        /// </summary>
        /// <returns>The sheet definitions.</returns>
        public static IReadOnlyList<ExcelSheetDefinition> Sheets()
        {
            return Sheets(new ImportOptionsResult());
        }

        /// <summary>
        /// Maps the read rows of the Staff sheet to the rows the procedure stages.
        /// </summary>
        /// <param name="rows">The rows of the sheet.</param>
        /// <returns>The staged rows.</returns>
        public static IReadOnlyList<StaffImportRowDTO> ToRows(IReadOnlyList<ExcelSheetRow> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            return
            [
                .. rows.Select(row => new StaffImportRowDTO
                {
                    RowNo = row.RowNumber,
                    Code = row.Text(Code),
                    Prefix = row.Text(Prefix),
                    FirstName = row.Text(FirstName),
                    MiddleName = row.Text(MiddleName),
                    LastName = row.Text(LastName),
                    Gender = row.Text(Gender),
                    DateOfBirth = row.Text(DateOfBirth),
                    BloodGroup = row.Text(BloodGroup),
                    MissionParish = row.Text(MissionParish),
                    Mobile = row.Text(Mobile),
                    Email = row.Text(Email),
                    AddressLine1 = row.Text(AddressLine1),
                    AddressLine2 = row.Text(AddressLine2),
                    City = row.Text(City),
                    State = row.Text(State),
                    ZipCode = row.Text(ZipCode),
                    Country = row.Text(Country),
                    LoginEmail = row.Text(LoginEmail),
                    Password = row.Text(Password)
                })
            ];
        }
    }

    /// <summary>
    /// The families and members import template (legacy ImportFamilyAndMember.xlsx, phase 4 step D): the two sheets, their headers and the mapping of the read rows.
    /// The members name their family by the Family Ref column (the legacy joined them by the family name, which mixed two families of the same name); the
    /// sign-in e-mail and password are needed only with Sign-In Access = Yes (the legacy asked them of every member); the code columns are read only when the
    /// parish types its codes.
    /// </summary>
    public static class FamilyImportTemplate
    {
        /// <summary>The name of the import in the log texts.</summary>
        public const string LogName = "family";

        /// <summary>The name of the family sheet.</summary>
        public const string FamilySheetName = "Families";

        /// <summary>The name of the member sheet.</summary>
        public const string MemberSheetName = "Members";

        /// <summary>Header of the family ref (both sheets).</summary>
        public const string FamilyRef = "Family Ref *";

        /// <summary>Header of the family code.</summary>
        public const string FamilyCode = "Family Id";

        /// <summary>Header of the family name.</summary>
        public const string FamilyName = "Family Name *";

        /// <summary>Header of the home phone.</summary>
        public const string HomePhone = "Home Phone *";

        /// <summary>Header of the family e-mail.</summary>
        public const string FamilyEmail = "Email *";

        /// <summary>Header of the mission parish.</summary>
        public const string MissionParish = "Mission Parish";

        /// <summary>Header of address line 1.</summary>
        public const string AddressLine1 = "Address Line 1 *";

        /// <summary>Header of address line 2.</summary>
        public const string AddressLine2 = "Address Line 2";

        /// <summary>Header of the city.</summary>
        public const string City = "City *";

        /// <summary>Header of the state (required for a country with states).</summary>
        public const string State = "State";

        /// <summary>Header of the zip code.</summary>
        public const string ZipCode = "Zip Code *";

        /// <summary>Header of the country.</summary>
        public const string Country = "Country *";

        /// <summary>Header of the member code.</summary>
        public const string MemberCode = "Member Id";

        /// <summary>Header of the head flag.</summary>
        public const string IsHead = "Head Of The Family";

        /// <summary>Header of the prefix.</summary>
        public const string Prefix = "Prefix";

        /// <summary>Header of the first name.</summary>
        public const string FirstName = "First Name *";

        /// <summary>Header of the middle name.</summary>
        public const string MiddleName = "Middle Name";

        /// <summary>Header of the last name.</summary>
        public const string LastName = "Last Name *";

        /// <summary>Header of the date of birth.</summary>
        public const string DateOfBirth = "Date Of Birth *";

        /// <summary>Header of the gender.</summary>
        public const string Gender = "Gender *";

        /// <summary>Header of the Hispanic flag.</summary>
        public const string Hispanic = "Hispanic";

        /// <summary>Header of the ethnicity.</summary>
        public const string Ethnicity = "Ethnicity *";

        /// <summary>Header of the relationship.</summary>
        public const string Relationship = "Relationship *";

        /// <summary>Header of the member's contact e-mail.</summary>
        public const string MemberEmail = "Email";

        /// <summary>Header of the mobile number.</summary>
        public const string Mobile = "Mobile Number *";

        /// <summary>Header of the blood group.</summary>
        public const string BloodGroup = "Blood Group *";

        /// <summary>Header of the marital status.</summary>
        public const string MaritalStatus = "Marital Status";

        /// <summary>Header of the sign-in access flag.</summary>
        public const string SignInAccess = "Sign-In Access";

        /// <summary>Header of the sign-in e-mail.</summary>
        public const string LoginEmail = "Sign-In Email";

        /// <summary>Header of the password.</summary>
        public const string Password = "Password";

        /// <summary>
        /// Returns the two sheets of the template with the drop-down lists of the parish.
        /// </summary>
        /// <param name="options">The lists of the parish.</param>
        /// <returns>The sheet definitions, Families first.</returns>
        public static IReadOnlyList<ExcelSheetDefinition> Sheets(FamilyImportOptionsResult options)
        {
            ArgumentNullException.ThrowIfNull(options);
            return
            [
                new ExcelSheetDefinition
                {
                    Name = FamilySheetName,
                    DataRows = ImportLimits.FamilyMaxRows,
                    Columns =
                    [
                        new ExcelColumnDefinition { Header = FamilyRef },
                        new ExcelColumnDefinition { Header = FamilyCode },
                        new ExcelColumnDefinition { Header = FamilyName },
                        new ExcelColumnDefinition { Header = HomePhone },
                        new ExcelColumnDefinition { Header = FamilyEmail },
                        new ExcelColumnDefinition { Header = MissionParish, Choices = [.. options.MissionParishes.Select(item => item.Name)] },
                        new ExcelColumnDefinition { Header = AddressLine1 },
                        new ExcelColumnDefinition { Header = AddressLine2 },
                        new ExcelColumnDefinition { Header = City },
                        new ExcelColumnDefinition { Header = State, Choices = [.. options.States.Select(item => item.Name)] },
                        new ExcelColumnDefinition { Header = ZipCode },
                        new ExcelColumnDefinition { Header = Country, Choices = [.. options.Countries.Select(item => item.Name)] }
                    ]
                },
                new ExcelSheetDefinition
                {
                    Name = MemberSheetName,
                    DataRows = ImportLimits.MemberMaxRows,
                    Columns =
                    [
                        new ExcelColumnDefinition { Header = FamilyRef },
                        new ExcelColumnDefinition { Header = MemberCode },
                        new ExcelColumnDefinition { Header = IsHead, Choices = ImportChoices.YesNo },
                        new ExcelColumnDefinition { Header = Prefix, Choices = [.. options.Prefixes.Select(item => item.Name)] },
                        new ExcelColumnDefinition { Header = FirstName },
                        new ExcelColumnDefinition { Header = MiddleName },
                        new ExcelColumnDefinition { Header = LastName },
                        new ExcelColumnDefinition { Header = DateOfBirth, IsDate = true },
                        new ExcelColumnDefinition { Header = Gender, Choices = ImportChoices.Genders },
                        new ExcelColumnDefinition { Header = Hispanic, Choices = ImportChoices.YesNo },
                        new ExcelColumnDefinition { Header = Ethnicity, Choices = [.. options.Ethnicities.Select(item => item.Name)] },
                        new ExcelColumnDefinition { Header = Relationship, Choices = [.. options.RelationshipTypes.Select(item => item.Name)] },
                        new ExcelColumnDefinition { Header = MemberEmail },
                        new ExcelColumnDefinition { Header = Mobile },
                        new ExcelColumnDefinition { Header = BloodGroup, Choices = [.. options.BloodGroups.Select(item => item.Name)] },
                        new ExcelColumnDefinition { Header = MaritalStatus, Choices = ImportChoices.MaritalStatuses },
                        new ExcelColumnDefinition { Header = SignInAccess, Choices = ImportChoices.YesNo },
                        new ExcelColumnDefinition { Header = LoginEmail },
                        new ExcelColumnDefinition { Header = Password, KeepSpaces = true }
                    ]
                }
            ];
        }

        /// <summary>
        /// Returns the two sheets of the template as the reader checks them (the headers and how each cell is read; no lists).
        /// </summary>
        /// <returns>The sheet definitions.</returns>
        public static IReadOnlyList<ExcelSheetDefinition> Sheets()
        {
            return Sheets(new FamilyImportOptionsResult());
        }

        /// <summary>
        /// Maps the read rows of the Families sheet to the rows the procedure stages.
        /// </summary>
        /// <param name="rows">The rows of the sheet.</param>
        /// <returns>The staged rows.</returns>
        public static IReadOnlyList<FamilyImportFamilyDTO> ToFamilies(IReadOnlyList<ExcelSheetRow> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            return
            [
                .. rows.Select(row => new FamilyImportFamilyDTO
                {
                    RowNo = row.RowNumber,
                    FamilyRef = row.Text(FamilyRef),
                    Code = row.Text(FamilyCode),
                    Name = row.Text(FamilyName),
                    HomePhone = row.Text(HomePhone),
                    Email = row.Text(FamilyEmail),
                    MissionParish = row.Text(MissionParish),
                    AddressLine1 = row.Text(AddressLine1),
                    AddressLine2 = row.Text(AddressLine2),
                    City = row.Text(City),
                    State = row.Text(State),
                    ZipCode = row.Text(ZipCode),
                    Country = row.Text(Country)
                })
            ];
        }

        /// <summary>
        /// Maps the read rows of the Members sheet to the rows the procedure stages.
        /// </summary>
        /// <param name="rows">The rows of the sheet.</param>
        /// <returns>The staged rows.</returns>
        public static IReadOnlyList<FamilyImportMemberDTO> ToMembers(IReadOnlyList<ExcelSheetRow> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            return
            [
                .. rows.Select(row => new FamilyImportMemberDTO
                {
                    RowNo = row.RowNumber,
                    FamilyRef = row.Text(FamilyRef),
                    Code = row.Text(MemberCode),
                    IsHead = row.Text(IsHead),
                    Prefix = row.Text(Prefix),
                    FirstName = row.Text(FirstName),
                    MiddleName = row.Text(MiddleName),
                    LastName = row.Text(LastName),
                    DateOfBirth = row.Text(DateOfBirth),
                    Gender = row.Text(Gender),
                    Hispanic = row.Text(Hispanic),
                    Ethnicity = row.Text(Ethnicity),
                    Relationship = row.Text(Relationship),
                    Email = row.Text(MemberEmail),
                    Mobile = row.Text(Mobile),
                    BloodGroup = row.Text(BloodGroup),
                    MaritalStatus = row.Text(MaritalStatus),
                    SignInAccess = row.Text(SignInAccess),
                    LoginEmail = row.Text(LoginEmail),
                    Password = row.Text(Password)
                })
            ];
        }
    }
}
