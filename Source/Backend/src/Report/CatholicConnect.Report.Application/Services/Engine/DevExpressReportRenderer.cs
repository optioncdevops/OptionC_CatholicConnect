namespace CatholicConnect.Report.Application.Services.Engine
{
    /// <summary>
    /// DevExpress XtraReports implementation of IReportRenderer: exports a built report to PDF, XLSX, CSV or DOCX in memory with the asynchronous export
    /// API. Stateless and registered as a singleton; how many reports run at the same time is limited by IReportGate, which the service holds around
    /// the read, the build and this export.
    /// </summary>
    public sealed class DevExpressReportRenderer: IReportRenderer
    {
        private const string PdfContentType = "application/pdf";
        private const string XlsxContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        private const string CsvContentType = "text/csv";
        private const string DocxContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

        /// <summary>
        /// Exports a built report to a file in the requested format.
        /// </summary>
        /// <remarks>
        /// Exports with ExportToPdfAsync, ExportToXlsxAsync, ExportToCsvAsync or ExportToDocxAsync into memory. The file name gets the format's extension
        /// (.pdf, .xlsx, .csv, .docx) unless it is empty (the file is then shown in the browser).
        /// </remarks>
        /// <param name="request">The report, the format and the file name without extension.</param>
        /// <param name="cancellationToken">Cancels the export when the client goes away.</param>
        /// <returns>The file content, media type and file name.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The format is not a ReportFormat value.</exception>
        public async Task<FileDownloadResult> RenderAsync(ReportRenderRequest request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            cancellationToken.ThrowIfCancellationRequested();
            using var stream = new MemoryStream();
            (string contentType, string extension) = request.Format switch
            {
                ReportFormat.Pdf => (PdfContentType, ".pdf"),
                ReportFormat.Xlsx => (XlsxContentType, ".xlsx"),
                ReportFormat.Csv => (CsvContentType, ".csv"),
                ReportFormat.Docx => (DocxContentType, ".docx"),
                _ => throw new ArgumentOutOfRangeException(nameof(request))
            };
            switch (request.Format)
            {
                case ReportFormat.Pdf:
                    await request.Report.ExportToPdfAsync(stream, null, cancellationToken);
                    break;
                case ReportFormat.Xlsx:
                    await request.Report.ExportToXlsxAsync(stream, null, cancellationToken);
                    break;
                case ReportFormat.Csv:
                    await request.Report.ExportToCsvAsync(stream, null, cancellationToken);
                    break;
                case ReportFormat.Docx:
                    await request.Report.ExportToDocxAsync(stream, null, cancellationToken);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(request));
            }

            return new FileDownloadResult { Content = stream.ToArray(), ContentType = contentType, FileName = request.FileName.Length == 0 ? string.Empty : request.FileName + extension };
        }
    }
}
