namespace CatholicConnect.Report.Application.Models.Engine
{
    /// <summary>
    /// The layout of a tabular report built in code by TabularReportBuilder: the title, the columns and the page orientation.
    /// </summary>
    public class TabularReportLayout
    {
        /// <summary>Gets or sets the Title Case title printed at the top of the first page.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the columns, left to right.</summary>
        public List<TabularColumn> Columns { get; set; } = [];

        /// <summary>Gets or sets a value indicating whether the page is A4 landscape (true) or portrait (false).</summary>
        public bool Landscape { get; set; }
    }
}
