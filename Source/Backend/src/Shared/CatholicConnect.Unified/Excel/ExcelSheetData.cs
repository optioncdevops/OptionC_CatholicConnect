namespace CatholicConnect.Unified.Excel
{
    /// <summary>
    /// Describes one worksheet to write with <see cref="IExcelWorkbookService.CreateWorkbook"/>: its name, its rows of text and the few formats a template needs.
    /// </summary>
    public class ExcelSheetData
    {
        /// <summary>
        /// Gets or sets the name of the worksheet (at most 31 characters, as Excel requires).
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the rows to write, first row first; a null or empty cell is left empty. Line breaks inside a cell are kept.
        /// </summary>
        public IReadOnlyList<IReadOnlyList<string?>> Rows { get; set; } = [];

        /// <summary>
        /// Gets or sets a value indicating whether the cells of the first row are written in bold (a header row).
        /// </summary>
        public bool BoldFirstRow { get; set; }

        /// <summary>
        /// Gets or sets the 1-based numbers of the columns whose cells below the first row carry the date format <see cref="DateFormat"/>, so a person who types a date in them enters a real Excel date.
        /// </summary>
        public IReadOnlyList<int> DateColumns { get; set; } = [];

        /// <summary>
        /// Gets or sets how many rows below the first row get the date format in each of <see cref="DateColumns"/>.
        /// </summary>
        public int DateRows { get; set; }

        /// <summary>
        /// Gets or sets the Excel number format code of the date columns, for example "yyyy-mm-dd".
        /// </summary>
        public string DateFormat { get; set; } = "yyyy-mm-dd";

        /// <summary>
        /// Gets or sets the column widths in characters, column 1 first; a column beyond the list keeps the default width.
        /// </summary>
        public IReadOnlyList<double> ColumnWidths { get; set; } = [];
    }

    /// <summary>
    /// The content of the first worksheet of a workbook as <see cref="IExcelWorkbookService.ReadFirstSheet"/> read it: text cells only.
    /// </summary>
    public class ExcelSheetContent
    {
        /// <summary>
        /// Gets or sets the name of the worksheet.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the rows read, row 1 first (index 0); every row has the same number of cells and an empty cell is null. A date cell is the text yyyy-MM-dd, a number its invariant text, a logical value True or False.
        /// </summary>
        public IReadOnlyList<IReadOnlyList<string?>> Rows { get; set; } = [];

        /// <summary>
        /// Gets or sets a value indicating whether the worksheet holds more rows than were read (the limit given to the reader was reached).
        /// </summary>
        public bool HasMoreRows { get; set; }
    }
}
