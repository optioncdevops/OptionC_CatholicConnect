namespace CatholicConnect.Unified.Excel
{
    /// <summary>
    /// One sheet of an import template: its name, its columns in order and how many data rows get the drop-down lists.
    /// </summary>
    public class ExcelSheetDefinition
    {
        /// <summary>
        /// Gets or sets the sheet name (the reader looks the sheet up by it).
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the columns in the order of the sheet (column A first).
        /// </summary>
        public IReadOnlyList<ExcelColumnDefinition> Columns { get; set; } = [];

        /// <summary>
        /// Gets or sets the most filled data rows the sheet takes (from row 2): the template gives these rows the drop-down lists and the reader refuses a sheet
        /// with more (ExcelReadStatus.TooManyRows) without reading the rest of the file.
        /// </summary>
        public int DataRows { get; set; }
    }
}
