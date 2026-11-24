namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// Limits and layout of the Import Staff workbook: the file rules (an .xlsx of at most 2 MB and 1,000 data rows, read in memory and never stored), the worksheet and column layout of the
    /// template and the number of errors the validation lists. The validator and the service use them; the frontend mirrors the file rules. The first twelve columns are the legacy file without its
    /// password column (the first password of every imported account is chosen at the commit); the last six are optional and complete the profile of the staff form.
    /// </summary>
    public static class StaffImportLimits
    {
        /// <summary>The largest workbook accepted, in bytes (2 MB).</summary>
        public const int MaxFileBytes = 2 * 1024 * 1024;

        /// <summary>The most data rows a workbook may hold (blank rows are not counted).</summary>
        public const int MaxDataRows = 1000;

        /// <summary>The most worksheet rows read, headings and blank rows included: a larger sheet is refused as too many rows.</summary>
        public const int MaxSheetRows = 5001;

        /// <summary>The most errors listed in a validation answer; a closing note says when more exist.</summary>
        public const int MaxListedErrors = 200;

        /// <summary>The number of columns read from the first worksheet.</summary>
        public const int ColumnCount = 18;

        /// <summary>The extension of an Excel workbook.</summary>
        public const string FileExtension = ".xlsx";

        /// <summary>The media type of an Excel workbook.</summary>
        public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        /// <summary>The file name the template is downloaded as.</summary>
        public const string TemplateFileName = "StaffTemplate.xlsx";

        /// <summary>The name of the worksheet that holds the staff.</summary>
        public const string StaffSheetName = "Staff";

        /// <summary>The name of the worksheet that lists the roles a staff member may be given.</summary>
        public const string RolesSheetName = "Role List";

        /// <summary>The name of the worksheet that lists the blood groups.</summary>
        public const string BloodGroupsSheetName = "Blood Group List";

        /// <summary>The name of the worksheet that lists the parishes of the diocese.</summary>
        public const string ParishesSheetName = "Parish List";

        /// <summary>The name of the worksheet that lists the mission parishes with their parish.</summary>
        public const string MissionParishesSheetName = "Cluster List";

        /// <summary>The heading of the last Staff column before the rename to Cluster; a file made from the old template is still accepted.</summary>
        public const string LegacyMissionParishHeading = "Mission Parish";

        /// <summary>The name of the worksheet that lists the countries.</summary>
        public const string CountriesSheetName = "Country List";

        /// <summary>The name of the worksheet that lists the states with their country.</summary>
        public const string StatesSheetName = "State List";

        /// <summary>The name of the worksheet with the instructions.</summary>
        public const string InstructionsSheetName = "Instructions";

        /// <summary>The text format of a date cell that is not an Excel date.</summary>
        public const string DateFormat = "yyyy-MM-dd";

        /// <summary>The Excel number format given to the date column of the template.</summary>
        public const string DateNumberFormat = "yyyy-mm-dd";

        /// <summary>The first byte of a zip package (an .xlsx is one): the letter P.</summary>
        public const byte ZipFirstByte = 0x50;

        /// <summary>The second byte of a zip package: the letter K.</summary>
        public const byte ZipSecondByte = 0x4B;

        /// <summary>Gets the headings of the Staff worksheet in column order; a star marks a required column.</summary>
        public static readonly IReadOnlyList<string> Headings =
        [
            "Staff Id", "First Name *", "Last Name *", "Gender *", "Mobile Number *", "Address Line 1 *", "Address Line 2", "City *", "State *", "Zip Code *", "Country *", "User Name *",
            "Role", "Birth Date", "Contact Email", "Blood Group", "Parish", "Cluster"
        ];

        /// <summary>Gets the widths of the columns of the Staff worksheet.</summary>
        public static readonly IReadOnlyList<double> ColumnWidths = [14, 22, 22, 12, 18, 32, 24, 20, 20, 14, 20, 32, 28, 16, 32, 18, 32, 32];
    }
}
