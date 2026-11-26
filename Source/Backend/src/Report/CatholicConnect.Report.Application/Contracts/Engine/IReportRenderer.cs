namespace CatholicConnect.Report.Application.Contracts.Engine
{
    /// <summary>
    /// Exports a built report to a file. The only part of the service that knows the export API of the report engine.
    /// </summary>
    public interface IReportRenderer
    {
        /// <summary>
        /// Exports a built report to a file in the requested format.
        /// </summary>
        /// <param name="request">The report, the format and the file name without extension.</param>
        /// <param name="cancellationToken">Cancels the wait for a render slot and the export when the client goes away.</param>
        /// <returns>The file content, media type and file name (with extension; empty when the request had no name).</returns>
        Task<FileDownloadResult> RenderAsync(ReportRenderRequest request, CancellationToken cancellationToken);
    }
}
