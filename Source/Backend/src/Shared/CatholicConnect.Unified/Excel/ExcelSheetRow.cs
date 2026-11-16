namespace CatholicConnect.Unified.Excel
{
    /// <summary>
    /// One filled data row of an uploaded sheet: its row number in the sheet and the text of each defined column (ConversionHelper.ToCellText).
    /// </summary>
    public class ExcelSheetRow
    {
        /// <summary>
        /// Gets or sets the row number in the sheet (the header is row 1, so the first data row is 2); the number the user finds the row by.
        /// </summary>
        public int RowNumber { get; set; }

        /// <summary>
        /// Gets or sets the text of each column of the sheet definition, keyed by its header; null for an empty cell.
        /// </summary>
        public IReadOnlyDictionary<string, string?> Values { get; set; } = new Dictionary<string, string?>();

        /// <summary>
        /// Returns the text of one column of the row.
        /// </summary>
        /// <param name="header">The header of the column.</param>
        /// <returns>The text, or null for an empty cell or an unknown header.</returns>
        public string? Text(string header)
        {
            return Values.TryGetValue(header, out string? value) ? value : null;
        }
    }
}
