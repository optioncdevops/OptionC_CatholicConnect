namespace CatholicConnect.Report.API.Controllers.ReportViewer
{
    /// <summary>
    /// The endpoint of the DevExpress Web Document Viewer (route "DXXRDV", from the DevExpress base class): a report viewer opens, pages,
    /// prints and exports reports through it. DevExpress Reporting needs this descendant to start. Signed-in users only.
    /// Hidden from Swagger: the actions belong to DevExpress.
    /// </summary>
    /// <param name="controllerService">The DevExpress service that runs the viewer requests.</param>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Report, IgnoreApi = true)]
    [SwaggerTag(ReportSwaggerOperationDocs.ReportViewerControllerDescription)]
    public class ReportViewerController(IWebDocumentViewerMvcControllerService controllerService): WebDocumentViewerController(controllerService)
    {
    }
}
