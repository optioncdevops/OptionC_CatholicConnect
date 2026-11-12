namespace CatholicConnect.Unified.Excel
{
    /// <summary>
    /// The outcome of reading an uploaded workbook against its template definition (ExcelWorkbookHelper.ReadSheets).
    /// </summary>
    public enum ExcelReadStatus
    {
        /// <summary>Every sheet was found with the expected headers and its rows were read.</summary>
        Read = 1,

        /// <summary>The file is not an Excel workbook (not a zip package, or a damaged one).</summary>
        NotAWorkbook = 2,

        /// <summary>A sheet of the template is missing (SheetName names it).</summary>
        SheetMissing = 3,

        /// <summary>The header row of a sheet differs from the template (SheetName names it).</summary>
        HeaderMismatch = 4,

        /// <summary>A sheet has more filled data rows than its definition takes (SheetName names it); reading stopped there.</summary>
        TooManyRows = 5
    }

    /// <summary>
    /// The rows of an uploaded workbook, or why it could not be read.
    /// </summary>
    public class ExcelReadResult
    {
        /// <summary>
        /// Gets or sets the outcome.
        /// </summary>
        public ExcelReadStatus Status { get; set; }

        /// <summary>
        /// Gets or sets the name of the sheet that is missing, has other headers or too many rows; null otherwise.
        /// </summary>
        public string? SheetName { get; set; }

        /// <summary>
        /// Gets or sets the filled data rows of each sheet, keyed by the sheet name; empty unless the status is Read.
        /// </summary>
        public IReadOnlyDictionary<string, IReadOnlyList<ExcelSheetRow>> Sheets { get; set; } = new Dictionary<string, IReadOnlyList<ExcelSheetRow>>();

        /// <summary>
        /// Returns the rows of one sheet.
        /// </summary>
        /// <param name="sheetName">The sheet name.</param>
        /// <returns>The rows, or an empty list for a sheet that was not read.</returns>
        public IReadOnlyList<ExcelSheetRow> Rows(string sheetName)
        {
            return Sheets.TryGetValue(sheetName, out var rows) ? rows : [];
        }
    }
}
