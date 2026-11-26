namespace CatholicConnect.Report.Infrastructure.Models.Input.Report
{
    /// <summary>
    /// The query that reads the rows of a report: the database, the stored procedure (a StoredProcedure constant), the scope with its value from the
    /// signed-in user's token, the row cap and the converted values of the report's declared parameters. Built on the server by the report engine; never
    /// bound from a request. The repository turns it into the SQL parameters.
    /// </summary>
    public class ReportDataQuery
    {
        /// <summary>Gets or sets the database that holds the report's data.</summary>
        public ReportDatabase Database { get; set; } = ReportDatabase.Parish;

        /// <summary>Gets or sets the schema-qualified stored procedure (a StoredProcedure constant).</summary>
        public string Procedure { get; set; } = string.Empty;

        /// <summary>Gets or sets the tenant the report is limited to; it decides the scope parameter (@DioceseId, @ParishId or @OrganizationId).</summary>
        public ReportScope Scope { get; set; } = ReportScope.Diocese;

        /// <summary>Gets or sets the value of the scope parameter, taken from the signed-in user's token.</summary>
        public int ScopeId { get; set; }

        /// <summary>Gets or sets the most rows the procedure may return (@MaxRows): Report:MaxRows + 1, so passing the limit can be seen.</summary>
        public int MaxRows { get; set; }

        /// <summary>Gets or sets the converted values of the report's declared parameters by name (without @).</summary>
        public IReadOnlyDictionary<string, object?> Values { get; set; } = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
    }
}
