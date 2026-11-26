namespace CatholicConnect.Report.Application.Models.Engine
{
    /// <summary>
    /// What the renderer exports: a built report, the format and the file name without extension (empty to show the file in the browser).
    /// </summary>
    public class ReportRenderRequest
    {
        /// <summary>Gets or sets the built report.</summary>
        public required XtraReport Report { get; set; }

        /// <summary>Gets or sets the format of the file.</summary>
        public ReportFormat Format { get; set; } = ReportFormat.Pdf;

        /// <summary>Gets or sets the download name without extension; empty sends no file name, so the browser shows the file (print preview).</summary>
        public string FileName { get; set; } = string.Empty;
    }
}
