namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// Limits and layout of the Import Vicariate workbook: the file rules (an .xlsx of at most 2 MB and 1,000 data rows, read in memory and never stored), the worksheet
    /// and column layout of the template and the number of errors the validation lists. The validator and the service use them; the frontend mirrors the file rules.
    /// </summary>
    public static class VicariateImportLimits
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
        public const int ColumnCount = 8;

        /// <summary>The extension of an Excel workbook.</summary>
        public const string FileExtension = ".xlsx";

        /// <summary>The media type of an Excel workbook.</summary>
        public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        /// <summary>The file name the template is downloaded as.</summary>
        public const string TemplateFileName = "VicariateTemplate.xlsx";

        /// <summary>The name of the worksheet that holds the vicariates.</summary>
        public const string VicariateSheetName = "Vicariate";

        /// <summary>The name of the worksheet that lists the vicars the diocese may choose from.</summary>
        public const string VicarsSheetName = "Vicar General List";

        /// <summary>The name of the worksheet with the instructions.</summary>
        public const string InstructionsSheetName = "Instructions";

        /// <summary>The text format of a date cell that is not an Excel date.</summary>
        public const string DateFormat = "yyyy-MM-dd";

        /// <summary>The Excel number format given to the date columns of the template.</summary>
        public const string DateNumberFormat = "yyyy-mm-dd";

        /// <summary>The first byte of a zip package (an .xlsx is one): the letter P.</summary>
        public const byte ZipFirstByte = 0x50;

        /// <summary>The second byte of a zip package: the letter K.</summary>
        public const byte ZipSecondByte = 0x4B;

        /// <summary>Gets the headings of the Vicariate worksheet in column order; a star marks a required column.</summary>
        public static readonly IReadOnlyList<string> Headings = ["Vicariate Id", "Vicariate Name *", "Vicar General *", "Start Date", "Establishment Date *", "Mobile Number *", "Email *", "Notes"];

        /// <summary>Gets the widths of the columns of the Vicariate worksheet.</summary>
        public static readonly IReadOnlyList<double> ColumnWidths = [16, 36, 36, 16, 20, 20, 32, 40];
    }
}
