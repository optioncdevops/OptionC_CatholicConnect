namespace CatholicConnect.Unified.Excel
{
    /// <summary>
    /// One column of an import template sheet: the header the user sees (and the reader checks), the optional list of choices offered as an in-cell drop-down,
    /// and how the cell text is read back.
    /// </summary>
    public class ExcelColumnDefinition
    {
        /// <summary>
        /// Gets or sets the header text of the column (row 1); a required column ends with " *" by convention.
        /// </summary>
        public string Header { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the choices of the drop-down of the column (display texts kept on the hidden datasource sheet); empty for a free-text column.
        /// </summary>
        public IReadOnlyList<string> Choices { get; set; } = [];

        /// <summary>
        /// Gets or sets a value indicating whether the column holds a date (a number in it is read as an Excel date serial).
        /// </summary>
        public bool IsDate { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether leading and trailing spaces belong to the value (a password); other text is trimmed.
        /// </summary>
        public bool KeepSpaces { get; set; }
    }
}
