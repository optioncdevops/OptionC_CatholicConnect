namespace CatholicConnect.Report.API.Controllers.CertificateDesigner
{
    /// <summary>
    /// The endpoint of the DevExpress Web Report Designer (route "DXXRD", from the DevExpress base class) for the own certificate templates of a parish or a diocese: the
    /// Report Settings page of the parish or diocese app opens one template at a time in the designer, which reads and saves its layout through ViewerLayoutStore.
    /// Signed-in users only, and every request of the designer protocol (the model, opening, the Field List, saving, the Preview hand-off) first needs Read/Write on
    /// Report Settings (OnActionExecutionAsync, read fresh from the database: the Parish feature for a token with a parish, else the Diocese feature 76 for a token
    /// with a diocese); GetDesignerModel also needs an active template of the token's parish or diocese, the save checks the right
    /// again, and a previewed design is checked like a saved one (CertificatePreviewCustomizationService). Hidden from Swagger: the actions belong to the DevExpress
    /// designer protocol.
    /// Deviation from rule 0.3 (one return line per action), like the Diocese legacy forwarder (open owner item, Report backend note): GetDesignerModel answers the
    /// DevExpress designer model (JSON built by IReportDesignerModelBuilder) instead of a ResultArgs envelope, so it first answers a refusal of the service as that
    /// ResultArgs and only then builds the model.
    /// </summary>
    /// <param name="controllerService">The DevExpress service that runs the designer requests.</param>
    /// <param name="reportService">The report service: the designer right and the parish or diocese template.</param>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Report, IgnoreApi = true)]
    [SwaggerTag(ReportSwaggerOperationDocs.CertificateDesignerControllerDescription)]
    public class CertificateDesignerController(IReportDesignerMvcControllerService controllerService, IReportService reportService): ReportDesignerController(controllerService)
    {
        /// <summary>
        /// Runs before every action of the designer (GetDesignerModel and the DevExpress protocol actions inherited from ReportDesignerController): refuses a user
        /// without Read/Write on Report Settings with the service's ResultArgs, so no designer request (open, Field List, save, Preview) is served to them.
        /// </summary>
        /// <param name="context">The action about to run.</param>
        /// <param name="next">The rest of the pipeline (the action).</param>
        /// <returns>A task that completes when the request is refused or served.</returns>
        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(next);
            var access = await reportService.GetCertificateDesignerAccessAsync();
            if (access.StatusCode != ErrorCodes.Success)
            {
                ResultArgsHandler.SetResultArgs(access, APIHttpType.HttpPost);
                context.Result = new ObjectResult(access) { StatusCode = (int)access.StatusCode };
                return;
            }

            await next();
        }

        #region POST Methods

        /// <summary>
        /// Returns the designer model of one parish certificate template, with only the controls of a certificate and no way to add data.
        /// </summary>
        /// <remarks>
        /// Purpose: The DevExpress designer of the parish app asks for its model (RequestOptions getDesignerModelAction "DXXRD/GetDesignerModel") with the report URL
        /// of the template, for example "BaptismCertificate?template=Custom100001".
        /// Request Flow: Designer POST (form field reportUrl) -> OnActionExecutionAsync (IReportService.GetCertificateDesignerAccessAsync) ->
        /// CertificateDesignerController.GetDesignerModel() -> IReportService.GetCertificateTemplateLayoutAsync() -> IReportDesignerModelBuilder (which reads the layout
        /// through ViewerLayoutStore.GetDataAsync).
        /// Validation Details: OnActionExecutionAsync refused a user without Read/Write on Report Settings (403); the service refuses a URL that is not an active
        /// template of the token's parish (404).
        /// Business Logic: The model allows no new, edited or removed data source, no SQL, JSON, federation or object data source wizard and no parameter editing; the
        /// designer opens one template only (no MDI). The design itself is checked again when it is saved (CertificateLayoutDraftValidator).
        /// Service Interaction: Calls IReportService.GetCertificateTemplateLayoutAsync() (the right was checked by OnActionExecutionAsync).
        /// Response Details: The designer model JSON with status 200; a refusal as the service's ResultArgs (401, 403, 404, 500).
        /// </remarks>
        /// <param name="reportUrl">The report URL of the template (form field, from the designer).</param>
        /// <param name="designerModelBuilder">The DevExpress designer model builder.</param>
        /// <returns>The designer model, or the refusal.</returns>
        /// <response code="200">The designer model.</response>
        /// <response code="403">No Read/Write right on Report Settings.</response>
        /// <response code="404">No such template of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost("[action]")]
        [SwaggerOperation(Summary = ReportSwaggerOperationDocs.GetDesignerModelSummary, Description = ReportSwaggerOperationDocs.GetDesignerModelDescription)]
        public async Task<IActionResult> GetDesignerModel([FromForm] string reportUrl, [FromServices] IReportDesignerModelBuilder designerModelBuilder)
        {
            ArgumentNullException.ThrowIfNull(designerModelBuilder);
            var template = await reportService.GetCertificateTemplateLayoutAsync(LayoutFactory.GetTemplateQuery(reportUrl ?? string.Empty));
            if (template.StatusCode != ErrorCodes.Success)
            {
                ResultArgsHandler.SetResultArgs(template, APIHttpType.HttpPost);
                return new ObjectResult(template) { StatusCode = (int)template.StatusCode };
            }

            designerModelBuilder.Report(reportUrl).DesignerUri(PrintCatalog.DesignerUri).ViewerUri(PrintCatalog.ViewerUri).AllowMDI(false).IsCustomSqlDisabled(true).DataSources(new Dictionary<string, object>());
            designerModelBuilder.DataSourceSettings(settings =>
            {
                settings.AllowAddDataSource = false;
                settings.AllowEditDataSource = false;
                settings.AllowRemoveDataSource = false;
            });
            designerModelBuilder.WizardSettings(settings =>
            {
                settings.EnableSqlDataSource = false;
                settings.EnableJsonDataSource = false;
                settings.EnableObjectDataSource = false;
                settings.EnableFederationDataSource = false;
            });
            designerModelBuilder.ParameterEditingSettings(settings =>
            {
                settings.AllowEditParameterCollection = false;
                settings.AllowEditProperties = false;
            });
            string model = await designerModelBuilder.BuildJsonModelAsync();
            return Content(model, InputType.ApplicationJson);
        }

        #endregion POST Methods
    }
}
