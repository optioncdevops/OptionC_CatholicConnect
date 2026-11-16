namespace CatholicConnect.Parish.Infrastructure.Models.Output.Report
{
    /// <summary>
    /// One catalogue column of a custom report type (Parish.CustomReportColumn).
    /// </summary>
    public class CustomReportColumnResult
    {
        /// <summary>Gets or sets the column identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the category ("Member Details", "Sacraments").</summary>
        public string Category { get; set; } = string.Empty;

        /// <summary>Gets or sets the label (the column header of the report).</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Gets or sets the column of the source view (the key of a row value).</summary>
        public string ColumnName { get; set; } = string.Empty;

        /// <summary>Gets or sets the value kind: 0 text, 1 date, 2 number.</summary>
        public byte ValueKind { get; set; }
    }

    /// <summary>
    /// A row of the custom report list.
    /// </summary>
    public class CustomReportListResult
    {
        /// <summary>Gets or sets the report identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the code (CR/MR/0001).</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the report type.</summary>
        public CustomReportType ReportType { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the time the report was saved (UTC).</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Gets or sets the number of chosen columns.</summary>
        public int ColumnCount { get; set; }
    }

    /// <summary>
    /// A saved custom report with its columns in order.
    /// </summary>
    public class CustomReportResult
    {
        /// <summary>Gets or sets the report identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the code.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the report type.</summary>
        public CustomReportType ReportType { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the time the report was saved (UTC).</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Gets or sets the chosen columns, in the order of the report.</summary>
        public List<CustomReportColumnResult> Columns { get; set; } = [];
    }

    /// <summary>
    /// One row of a custom report: the id of the person or family of the row (the view's Id, a stable key) and the values in the order of the columns (text, a
    /// date or a number; null when empty).
    /// </summary>
    public class CustomReportRowResult
    {
        /// <summary>Gets or sets the id of the row's person or family.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the values, in the order of the columns.</summary>
        public List<object?> Values { get; set; } = [];
    }

    /// <summary>
    /// One page of a custom report (Parish.usp_CustomReport_Run): the columns in order, the rows of the page and the count.
    /// </summary>
    public class CustomReportDataResult
    {
        /// <summary>Gets or sets the columns, in order (only catalogue columns of the type).</summary>
        public List<CustomReportColumnResult> Columns { get; set; } = [];

        /// <summary>Gets or sets the rows of the page.</summary>
        public List<CustomReportRowResult> Rows { get; set; } = [];

        /// <summary>Gets or sets the number of rows of the report.</summary>
        public int TotalCount { get; set; }

        /// <summary>Gets or sets the page number.</summary>
        public int PageNumber { get; set; }

        /// <summary>Gets or sets the page size.</summary>
        public int PageSize { get; set; }
    }

    /// <summary>
    /// A custom report ready to print (decision P74): the letterhead, the title (the report name), the filter lines (the type and the description), the columns,
    /// every row (at most ReportLimits.PrintRowsMax) and the time it was read.
    /// </summary>
    public class CustomReportPrintResult
    {
        /// <summary>Gets or sets the letterhead with the logo.</summary>
        public ReportHeaderResult Header { get; set; } = new();

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the lines under the title.</summary>
        public List<string> FilterLines { get; set; } = [];

        /// <summary>Gets or sets the columns, in order.</summary>
        public List<CustomReportColumnResult> Columns { get; set; } = [];

        /// <summary>Gets or sets the rows.</summary>
        public List<CustomReportRowResult> Rows { get; set; } = [];

        /// <summary>Gets or sets the number of rows.</summary>
        public int TotalCount { get; set; }

        /// <summary>Gets or sets the time the report was read (UTC).</summary>
        public DateTime PrintedOn { get; set; }
    }

    /// <summary>
    /// The outcome row of a custom report save, update or delete (Parish.usp_CustomReport_Manage 1 to 3).
    /// </summary>
    public class CustomReportSaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an add (positive), 1 after an update or delete, or a CustomReportSaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The refusals of Parish.usp_CustomReport_Manage.
    /// </summary>
    public enum CustomReportSaveStatus
    {
        /// <summary>A chosen column is not a catalogue column of the type, or none was chosen.</summary>
        ColumnsInvalid = -2,

        /// <summary>The parish or the report was not found.</summary>
        NotFound = 0,

        /// <summary>The update or the delete was done.</summary>
        Done = 1,

        /// <summary>The name is used by a live report of the parish.</summary>
        NameUsed = -99
    }
}
