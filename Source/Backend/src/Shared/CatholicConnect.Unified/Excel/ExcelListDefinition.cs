namespace CatholicConnect.Unified.Excel
{
    /// <summary>
    /// An exported list (a report sent as .xlsx): the title lines above the table (the issuer, the report title, the filters), the columns, the rows and a
    /// line under the table (printed on and by). ExcelListWriter.Build turns it into one worksheet.
    /// </summary>
    public class ExcelListDefinition
    {
        /// <summary>
        /// Gets or sets the worksheet name (at most 31 characters; a longer one is cut).
        /// </summary>
        public string SheetName { get; set; } = "Report";

        /// <summary>
        /// Gets or sets the lines above the table: the first is the issuer (written in bold), then the title and the filters; empty lines are skipped.
        /// </summary>
        public IReadOnlyList<string?> TitleLines { get; set; } = [];

        /// <summary>
        /// Gets or sets the columns of the table, in order.
        /// </summary>
        public IReadOnlyList<ExcelListColumn> Columns { get; set; } = [];

        /// <summary>
        /// Gets or sets the rows of the table; each row holds one value per column, in the order of the columns (a null value leaves the cell empty).
        /// </summary>
        public IReadOnlyList<IReadOnlyList<object?>> Rows { get; set; } = [];

        /// <summary>
        /// Gets or sets the line under the table (for example "Printed On 2026-11-14 10:30 By Jane Doe"), or null for none.
        /// </summary>
        public string? FooterLine { get; set; }
    }
}
