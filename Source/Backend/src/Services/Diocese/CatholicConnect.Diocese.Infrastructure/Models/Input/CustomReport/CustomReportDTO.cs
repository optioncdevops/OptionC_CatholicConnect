namespace CatholicConnect.Diocese.Infrastructure.Models.Input.CustomReport
{
    /// <summary>
    /// The editable columns every custom report save sends (add and update). The diocese, the type of an existing report and the audit columns are never part of the update body.
    /// </summary>
    public class CustomReportBaseDTO
    {
        /// <summary>
        /// Gets or sets the report name, unique per diocese and report type.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the report description, or null.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Gets or sets the ids of the catalogue columns the report shows, in display order: 1 to 40, each once, each an active column of the report type.
        /// </summary>
        public List<int> ColumnIds { get; set; } = [];
    }

    /// <summary>
    /// Input DTO to add a custom report: the editable columns plus the report type. Bound from the request body of CustomReportController.SaveCustomReport.
    /// </summary>
    public class CustomReportDTO: CustomReportBaseDTO
    {
        /// <summary>
        /// Gets or sets the report type: 4 Pastor, 5 Staff, 6 Religious Men, 7 Religious Women. It never changes afterwards.
        /// </summary>
        public int TypeId { get; set; }
    }

    /// <summary>
    /// Input DTO to update a custom report: the editable columns plus the identifier. Bound from the request body of CustomReportController.UpdateCustomReport.
    /// </summary>
    public class CustomReportUpdateDTO: CustomReportBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the report to update.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the custom report list: paging, search (prefix of the name or of the code) and sort (code, name, type, description). Bound from the query string of
    /// CustomReportController.GetCustomReports.
    /// </summary>
    public class CustomReportQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Query of the column catalogue of one report type. Bound from the query string of CustomReportController.GetCustomReportColumns.
    /// </summary>
    public class CustomReportColumnsQueryDTO
    {
        /// <summary>
        /// Gets or sets the report type: 4 Pastor, 5 Staff, 6 Religious Men, 7 Religious Women.
        /// </summary>
        public int TypeId { get; set; }
    }

    /// <summary>
    /// Query to run a custom report: paging, search (prefix of the first or last name) and sort (lastName, firstName, email), and either a saved report (ReportId) or the builder preview
    /// (TypeId with ColumnIds). Bound from the query string of CustomReportController.RunCustomReport.
    /// </summary>
    public class CustomReportRunQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the saved report to run, or null for the builder preview.
        /// </summary>
        public int? ReportId { get; set; }

        /// <summary>
        /// Gets or sets the report type of the builder preview (4 to 7); null when a saved report is run.
        /// </summary>
        public int? TypeId { get; set; }

        /// <summary>
        /// Gets or sets the catalogue column ids of the builder preview, in display order (1 to 40, each once); empty when a saved report is run.
        /// </summary>
        public List<int> ColumnIds { get; set; } = [];
    }
}
