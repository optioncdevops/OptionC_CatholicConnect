namespace CatholicConnect.Report.Infrastructure.Constants
{
    /// <summary>
    /// The file formats a report is exported to. The numbers are part of the API contract (the Format value of an export request); never renumber them.
    /// </summary>
    public enum ReportFormat
    {
        /// <summary>Portable Document Format (application/pdf); also used to print, shown in the browser instead of downloaded.</summary>
        Pdf = 1,

        /// <summary>Excel workbook (.xlsx).</summary>
        Xlsx = 2,

        /// <summary>Comma-separated values (.csv), UTF-8.</summary>
        Csv = 3,

        /// <summary>Word document (.docx).</summary>
        Docx = 4
    }
}
