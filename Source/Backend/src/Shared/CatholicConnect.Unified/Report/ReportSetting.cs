namespace CatholicConnect.Unified.Report
{
    /// <summary>
    /// Typed binding of the "Report" configuration section of the Report service: the limits that protect the host while a report is built and exported.
    /// </summary>
    public class ReportSetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "Report";

        /// <summary>
        /// Gets or sets the largest number of rows one report may read (Report:MaxRows). A report whose query returns more rows is refused with a
        /// message asking the user to narrow the filters, before anything is rendered. A value below 1 is read as 1.
        /// </summary>
        public int MaxRows { get; set => field = Math.Max(1, value); } = 50000;

        /// <summary>
        /// Gets or sets how many reports the host renders at the same time (Report:MaxConcurrentRenders); further requests wait for a free slot,
        /// so a burst of large exports cannot exhaust the memory of the host. A value below 1 is read as 1.
        /// </summary>
        public int MaxConcurrentRenders { get; set => field = Math.Max(1, value); } = 2;
    }
}
