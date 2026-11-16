namespace CatholicConnect.Unified.Excel
{
    /// <summary>
    /// One column of an exported list: the header text and how its values are written.
    /// </summary>
    public class ExcelListColumn
    {
        /// <summary>
        /// Gets or sets the header text of the column.
        /// </summary>
        public string Header { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets how the values of the column are written.
        /// </summary>
        public ExcelListValueKind Kind { get; set; } = ExcelListValueKind.Text;
    }
}
