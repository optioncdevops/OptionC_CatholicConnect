namespace CatholicConnect.Diocese.Infrastructure.Models.Output.CustomReport
{
    /// <summary>
    /// A custom report as the list shows it (Diocese.usp_CustomReport_Manage ActionId 5).
    /// </summary>
    public class CustomReportSummaryResult
    {
        /// <summary>
        /// Gets or sets the report identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the report code, CR/{PR|SR|RMR|RWR}/DIO-{DioceseId}/{Id}.
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the report type: 4 Pastor, 5 Staff, 6 Religious Men, 7 Religious Women.
        /// </summary>
        public int TypeId { get; set; }

        /// <summary>
        /// Gets or sets the name of the report type.
        /// </summary>
        public string TypeName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the report name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the report description, or null.
        /// </summary>
        public string? Description { get; set; }
    }

    /// <summary>
    /// One custom report with its column ids (Diocese.usp_CustomReport_Manage ActionId 4). It is a type of its own because Dapper caches the reader of a procedure per result type, and the list
    /// rows and the single row must not share a type.
    /// </summary>
    public class CustomReportResult: CustomReportSummaryResult
    {
        /// <summary>
        /// Gets or sets the ids of the catalogue columns of the report, in display order.
        /// </summary>
        public List<int> ColumnIds { get; set; } = [];
    }

    /// <summary>
    /// One column of the catalogue of a report type (Diocese.usp_CustomReport_Manage ActionId 6).
    /// </summary>
    public class CustomReportColumnResult
    {
        /// <summary>
        /// Gets or sets the stable column id (report type * 100 + a number).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the category the column is grouped under (Personal Details, Contact Information, ...).
        /// </summary>
        public string Category { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the column label (the header of the column in a report).
        /// </summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets how a cell of the column is formatted: 0 text, 1 date (yyyy-MM-dd), 2 number.
        /// </summary>
        public int ValueKind { get; set; }
    }

    /// <summary>
    /// The columns of one category of the catalogue, in display order.
    /// </summary>
    public class CustomReportColumnGroupResult
    {
        /// <summary>
        /// Gets or sets the category name.
        /// </summary>
        public string Category { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the columns of the category.
        /// </summary>
        public List<CustomReportColumnResult> Columns { get; set; } = [];
    }

    /// <summary>
    /// One cell of a report run (Diocese.usp_CustomReport_Run): the value of one chosen column of one person of the page.
    /// </summary>
    public class CustomReportCellResult
    {
        /// <summary>
        /// Gets or sets the number of the row in the page, starting at 1.
        /// </summary>
        public int RowNo { get; set; }

        /// <summary>
        /// Gets or sets the catalogue column id of the cell.
        /// </summary>
        public int ColumnId { get; set; }

        /// <summary>
        /// Gets or sets the value as text (dates as yyyy-MM-dd), or null when the person has none.
        /// </summary>
        public string? Value { get; set; }
    }

    /// <summary>
    /// The cells of one page of a report run and the total number of people of the report (the repository's answer; the service pivots the cells into rows).
    /// </summary>
    public class CustomReportPageResult
    {
        /// <summary>
        /// Gets or sets the cells of the page, by row and then by the position of the chosen column.
        /// </summary>
        public List<CustomReportCellResult> Cells { get; set; } = [];

        /// <summary>
        /// Gets or sets the number of people of the report (all pages).
        /// </summary>
        public int TotalCount { get; set; }
    }

    /// <summary>
    /// The answer of a report run: the chosen columns as headers and one array of values per person, aligned with the columns.
    /// </summary>
    public class CustomReportRunResult
    {
        /// <summary>
        /// Gets or sets the chosen columns, in display order: the headers.
        /// </summary>
        public List<CustomReportColumnResult> Columns { get; set; } = [];

        /// <summary>
        /// Gets or sets the rows of the page: each row has one value (text, dates as yyyy-MM-dd, or null) per column, in the order of Columns.
        /// </summary>
        public List<List<string?>> Rows { get; set; } = [];

        /// <summary>
        /// Gets or sets the number of people of the report (all pages).
        /// </summary>
        public int TotalCount { get; set; }

        /// <summary>
        /// Gets or sets the page number returned.
        /// </summary>
        public int PageNumber { get; set; }

        /// <summary>
        /// Gets or sets the page size asked for.
        /// </summary>
        public int PageSize { get; set; }
    }

    /// <summary>
    /// The result codes of the add, update and delete actions of Diocese.usp_CustomReport_Manage (an add returns the new id when positive).
    /// </summary>
    public enum CustomReportSaveStatus
    {
        /// <summary>A live report of the same type in the diocese already has this name.</summary>
        NameExists = -99,

        /// <summary>The report type is not one the diocese offers (4 to 7).</summary>
        TypeInvalid = -3,

        /// <summary>A column is not an active catalogue column of the report type, or none was sent, or too many.</summary>
        ColumnsInvalid = -2,

        /// <summary>The report is not a live report of the diocese.</summary>
        NotFound = 0,

        /// <summary>The report was updated or deleted.</summary>
        Done = 1
    }
}
