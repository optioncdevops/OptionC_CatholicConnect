namespace CatholicConnect.Parish.Infrastructure.Models.Input.Report
{
    /// <summary>
    /// The add form of a custom report (feature 70, decision P73): the type, the name, the description and the chosen catalogue columns in their order.
    /// </summary>
    public class CustomReportDTO
    {
        /// <summary>Gets or sets the report type (it never changes after the save).</summary>
        public CustomReportType ReportType { get; set; } = CustomReportType.Member;

        /// <summary>Gets or sets the name (required, unique among the parish's live reports, CustomReportLimits.NameMaxLength).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the description, or null (CustomReportLimits.DescriptionMaxLength).</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the chosen catalogue columns (Parish.CustomReportColumn ids of the type), in the order of the report.</summary>
        public List<int> ColumnIds { get; set; } = [];
    }

    /// <summary>
    /// The edit form of a custom report: the identifier, the name, the description and the columns (the type stays).
    /// </summary>
    public class CustomReportUpdateDTO
    {
        /// <summary>Gets or sets the report identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name (required, unique among the parish's live reports).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the chosen catalogue columns, in the order of the report.</summary>
        public List<int> ColumnIds { get; set; } = [];
    }

    /// <summary>
    /// Query of the preview of a custom report that is not saved yet (the builder's Refresh Data): the type, the columns and the page. Bound from the query string
    /// (`columnIds=1&amp;columnIds=7`); the search and the sort of the paging are not used (the order is fixed per type).
    /// </summary>
    public class CustomReportPreviewQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the report type.</summary>
        public CustomReportType ReportType { get; set; } = CustomReportType.Member;

        /// <summary>Gets or sets the chosen catalogue columns, in order.</summary>
        public List<int> ColumnIds { get; set; } = [];
    }

    /// <summary>
    /// Query of the custom report list: the paging, the search (the prefix of the name or the code) and the sort (name, code, reportType, createdAt).
    /// </summary>
    public class CustomReportListQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Query of one page of a saved custom report (the viewer): the report and the page; the search and the sort are not used.
    /// </summary>
    public class CustomReportRunQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the report identifier.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The custom report types of a parish (the legacy type ids; 4 Pastor and 5 diocese Staff belong to the diocese portal).
    /// </summary>
    public enum CustomReportType
    {
        /// <summary>The members (with their family, address and sacraments).</summary>
        Member = 1,

        /// <summary>The staff.</summary>
        Staff = 2,

        /// <summary>The families.</summary>
        Family = 3,

        /// <summary>The religious men of the parish.</summary>
        ReligiousMen = 6,

        /// <summary>The religious women of the parish.</summary>
        ReligiousWomen = 7
    }
}
