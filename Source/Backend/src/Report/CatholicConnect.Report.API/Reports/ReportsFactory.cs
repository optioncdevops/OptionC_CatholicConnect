namespace CatholicConnect.Report.API.Reports
{
    /// <summary>
    /// Creates the report of a report name (ReportNames). The caller disposes the report.
    /// </summary>
    public static class ReportsFactory
    {
        /// <summary>
        /// Creates the named report, without data.
        /// </summary>
        /// <param name="name">The report name, the part of the report URL before "?".</param>
        /// <returns>The report, or null when the name is not known.</returns>
        public static XtraReport? GetReport(string name)
        {
            return name switch
            {
                ReportNames.DioceseList => new DioceseListReport(),
                _ => null,
            };
        }
    }
}
