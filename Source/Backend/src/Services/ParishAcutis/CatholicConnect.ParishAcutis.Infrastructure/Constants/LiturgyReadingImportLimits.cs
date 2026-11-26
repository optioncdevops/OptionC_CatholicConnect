namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// Limits and fixed names of the Excel import of the liturgy readings (phase 7, MAPPING row 6.6): the upload rules, the worksheet layout and the columns of the template.
    /// The upload validator, the service and the template builder read these values; the frontend schema mirrors the file limits. The text limits of a row are those of
    /// <see cref="LiturgyReadingLimits"/>.
    /// </summary>
    public static class LiturgyReadingImportLimits
    {
        /// <summary>The largest upload in bytes (2 MB).</summary>
        public const int MaxFileBytes = 2 * 1024 * 1024;

        /// <summary>The most data rows (rows with at least one filled cell, the header not counted) one file may hold: a leap year with room to spare for a few special days.</summary>
        public const int MaxDataRows = 1000;

        /// <summary>The most worksheet rows read, the header and blank rows included; a worksheet whose used range goes further is refused as too large.</summary>
        public const int MaxSheetRows = 5001;

        /// <summary>The most bytes all parts of the workbook package may hold unpacked (20 MB; an upload is at most 2 MB, so a larger total is a zip bomb). Checked before the workbook is opened.</summary>
        public const long MaxUncompressedBytes = 20L * 1024 * 1024;

        /// <summary>The most parts (zip entries) a workbook package may have; a real workbook of the template has about ten.</summary>
        public const int MaxArchiveEntries = 200;

        /// <summary>The size of the buffer used to count the real unpacked size of a part (the size the zip header declares is not trusted).</summary>
        public const int InspectBufferBytes = 81920;

        /// <summary>The most errors listed in one answer; a file with more errors lists the first ones and a closing note.</summary>
        public const int MaxListedErrors = 200;

        /// <summary>The number of columns of the template (the nine content columns of a reading); further columns of an upload are ignored.</summary>
        public const int ColumnCount = 9;

        /// <summary>The file extension an upload must have, lower case with the dot.</summary>
        public const string FileExtension = ".xlsx";

        /// <summary>The media type of an .xlsx workbook.</summary>
        public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        /// <summary>The download name of the template.</summary>
        public const string TemplateFileName = "LiturgyReadingTemplate.xlsx";

        /// <summary>The name of the worksheet that holds the readings (the first worksheet of the template).</summary>
        public const string ReadingSheetName = "Reading";

        /// <summary>The name of the worksheet that explains the columns (the second worksheet of the template; an upload ignores it).</summary>
        public const string InstructionsSheetName = "Instructions";

        /// <summary>The exact format of a date typed as text in the date column, and the format dates are written in.</summary>
        public const string DateFormat = "yyyy-MM-dd";

        /// <summary>The Excel number format code of the date column of the template.</summary>
        public const string DateNumberFormat = "yyyy-mm-dd";

        /// <summary>The first byte of a zip package, which every .xlsx workbook is ("P" of "PK").</summary>
        public const byte ZipFirstByte = 0x50;

        /// <summary>The second byte of a zip package ("K" of "PK").</summary>
        public const byte ZipSecondByte = 0x4B;

        /// <summary>The heading of each column of the first worksheet, in order; a * marks a required column. An upload must have these headings (case and surrounding spaces are ignored).</summary>
        public static readonly IReadOnlyList<string> Headings = ["Date *", "Title *", "First Reading *", "Psalm", "Second Reading", "Alleluia *", "Gospel *", "Day Of Special", "Notes"];

        /// <summary>The column widths of the template in characters, in the order of <see cref="Headings"/>.</summary>
        public static readonly IReadOnlyList<double> ColumnWidths = [14, 40, 50, 30, 50, 30, 50, 30, 40];
    }
}
