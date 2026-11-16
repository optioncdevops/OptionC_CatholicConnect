namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// Limits and layout of the Import Parish workbook: the file rules (an .xlsx of at most 2 MB and 1,000 data rows, read in memory and never stored), the worksheet and column
    /// layout of the template and the number of errors the validation lists. The validator and the service use them; the frontend mirrors the file rules. The first fourteen columns
    /// are the legacy file (the vicariate and the pastor are chosen from the worksheets of the template); the last four hold the login of the parish administrator, which a new
    /// parish needs.
    /// </summary>
    public static class ParishImportLimits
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
        public const string TemplateFileName = "ParishTemplate.xlsx";

        /// <summary>The name of the worksheet that holds the parishes.</summary>
        public const string ParishSheetName = "Parish";

        /// <summary>The name of the worksheet that lists the vicariates of the diocese.</summary>
        public const string VicariatesSheetName = "Vicariate List";

        /// <summary>The name of the worksheet that lists the pastors who have no parish yet.</summary>
        public const string PastorsSheetName = "Pastor List";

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

        /// <summary>Gets the headings of the Parish worksheet in column order; a star marks a required column.</summary>
        public static readonly IReadOnlyList<string> Headings =
        [
            "Parish Id", "Parish Name *", "Patron *", "Vicariate Name", "Establishment Date *", "Pastor", "Address Line 1 *", "Address Line 2", "City *", "State *", "Country *", "Zip Code *",
            "Mobile Number *", "Email *", "Administrator First Name *", "Administrator Last Name *", "Administrator Email *", "Administrator Password *"
        ];

        /// <summary>Gets the widths of the columns of the Parish worksheet.</summary>
        public static readonly IReadOnlyList<double> ColumnWidths = [14, 32, 28, 30, 20, 30, 32, 24, 20, 20, 20, 14, 18, 32, 24, 24, 32, 24];
    }
}
