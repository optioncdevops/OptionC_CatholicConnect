namespace CatholicConnect.Parish.API.Controllers.Report
{
    /// <summary>
    /// API controller for the sacramental reports of the Parish microservice: Baptism (feature 79), Holy Eucharist (80), Confirmation (81), Matrimony (82) and
    /// Bereavement And Funeral (83). Every action needs a signed-in user with a right on the report's feature (reading is the only action); the parish is the token's
    /// (the legacy reports were anonymous, and the Baptism report took the diocese and the parish from the browser).
    /// Service Responsibility:
    /// - ISacramentReportService returns ResultArgs; Print answers the rows with the letterhead and Export answers an .xlsx file (decision P74).
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.SacramentReport.ControllerDescription)]
    public class SacramentReportController(ISacramentReportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the baptism report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Baptism Report grid.
        /// Request Flow: Client API GET -> SacramentReportController.GetBaptismReport() -> ISacramentReportService.GetBaptismReportAsync() -> Database.
        /// Validation Details: ReportRangeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 79.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentReportService.GetBaptismReportAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>One page of rows.</returns>
        /// <response code="200">One page of rows.</response>
        /// <response code="400">The range or the paging is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.BaptismReport)]
        [ActionName(ApiActionName.Parish.GetBaptismReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentReport.GetBaptismReportSummary, Description = ParishSwaggerOperationDocs.SacramentReport.GetBaptismReportDescription)]
        public async Task<IActionResult> GetBaptismReport([FromQuery] ReportRangeQueryDTO query)
        {
            return ApiResultArgs(await service.GetBaptismReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the baptism report ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of the Baptism Report.
        /// Request Flow: Client API GET -> SacramentReportController.PrintBaptismReport() -> ISacramentReportService.PrintBaptismReportAsync() -> Database.
        /// Validation Details: ReportRangeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 79.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentReportService.PrintBaptismReportAsync().
        /// Response Details: Standard ResultArgs holding a ReportPrintResult with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>The rows with the letterhead.</returns>
        /// <response code="200">The rows with the letterhead.</response>
        /// <response code="400">The range or the paging is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">More rows than one print holds.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.BaptismReport)]
        [ActionName(ApiActionName.Parish.PrintBaptismReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentReport.PrintBaptismReportSummary, Description = ParishSwaggerOperationDocs.SacramentReport.PrintBaptismReportDescription)]
        public async Task<IActionResult> PrintBaptismReport([FromQuery] ReportRangeQueryDTO query)
        {
            return ApiResultArgs(await service.PrintBaptismReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the baptism report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Baptism Report.
        /// Request Flow: Client API GET -> SacramentReportController.ExportBaptismReport() -> ISacramentReportService.ExportBaptismReportAsync() -> Database.
        /// Validation Details: ReportRangeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 79.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentReportService.ExportBaptismReportAsync().
        /// Response Details: The .xlsx file with status 200, or the ResultArgs envelope with 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="400">The range or the paging is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">More rows than one export holds.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.BaptismReport)]
        [ActionName(ApiActionName.Parish.ExportBaptismReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentReport.ExportBaptismReportSummary, Description = ParishSwaggerOperationDocs.SacramentReport.ExportBaptismReportDescription)]
        public async Task<IActionResult> ExportBaptismReport([FromQuery] ReportRangeQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportBaptismReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the holy eucharist report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Holy Eucharist Report grid.
        /// Request Flow: Client API GET -> SacramentReportController.GetEucharistReport() -> ISacramentReportService.GetEucharistReportAsync() -> Database.
        /// Validation Details: ReportRangeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 80.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentReportService.GetEucharistReportAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>One page of rows.</returns>
        /// <response code="200">One page of rows.</response>
        /// <response code="400">The range or the paging is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.EucharistReport)]
        [ActionName(ApiActionName.Parish.GetEucharistReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentReport.GetEucharistReportSummary, Description = ParishSwaggerOperationDocs.SacramentReport.GetEucharistReportDescription)]
        public async Task<IActionResult> GetEucharistReport([FromQuery] ReportRangeQueryDTO query)
        {
            return ApiResultArgs(await service.GetEucharistReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the holy eucharist report ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of the Holy Eucharist Report.
        /// Request Flow: Client API GET -> SacramentReportController.PrintEucharistReport() -> ISacramentReportService.PrintEucharistReportAsync() -> Database.
        /// Validation Details: ReportRangeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 80.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentReportService.PrintEucharistReportAsync().
        /// Response Details: Standard ResultArgs holding a ReportPrintResult with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>The rows with the letterhead.</returns>
        /// <response code="200">The rows with the letterhead.</response>
        /// <response code="400">The range or the paging is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">More rows than one print holds.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.EucharistReport)]
        [ActionName(ApiActionName.Parish.PrintEucharistReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentReport.PrintEucharistReportSummary, Description = ParishSwaggerOperationDocs.SacramentReport.PrintEucharistReportDescription)]
        public async Task<IActionResult> PrintEucharistReport([FromQuery] ReportRangeQueryDTO query)
        {
            return ApiResultArgs(await service.PrintEucharistReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the holy eucharist report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Holy Eucharist Report.
        /// Request Flow: Client API GET -> SacramentReportController.ExportEucharistReport() -> ISacramentReportService.ExportEucharistReportAsync() -> Database.
        /// Validation Details: ReportRangeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 80.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentReportService.ExportEucharistReportAsync().
        /// Response Details: The .xlsx file with status 200, or the ResultArgs envelope with 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="400">The range or the paging is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">More rows than one export holds.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.EucharistReport)]
        [ActionName(ApiActionName.Parish.ExportEucharistReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentReport.ExportEucharistReportSummary, Description = ParishSwaggerOperationDocs.SacramentReport.ExportEucharistReportDescription)]
        public async Task<IActionResult> ExportEucharistReport([FromQuery] ReportRangeQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportEucharistReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the confirmation report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirmation Report grid.
        /// Request Flow: Client API GET -> SacramentReportController.GetConfirmationReport() -> ISacramentReportService.GetConfirmationReportAsync() -> Database.
        /// Validation Details: ReportRangeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 81.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentReportService.GetConfirmationReportAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>One page of rows.</returns>
        /// <response code="200">One page of rows.</response>
        /// <response code="400">The range or the paging is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.ConfirmationReport)]
        [ActionName(ApiActionName.Parish.GetConfirmationReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentReport.GetConfirmationReportSummary, Description = ParishSwaggerOperationDocs.SacramentReport.GetConfirmationReportDescription)]
        public async Task<IActionResult> GetConfirmationReport([FromQuery] ReportRangeQueryDTO query)
        {
            return ApiResultArgs(await service.GetConfirmationReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the confirmation report ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of the Confirmation Report.
        /// Request Flow: Client API GET -> SacramentReportController.PrintConfirmationReport() -> ISacramentReportService.PrintConfirmationReportAsync() -> Database.
        /// Validation Details: ReportRangeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 81.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentReportService.PrintConfirmationReportAsync().
        /// Response Details: Standard ResultArgs holding a ReportPrintResult with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>The rows with the letterhead.</returns>
        /// <response code="200">The rows with the letterhead.</response>
        /// <response code="400">The range or the paging is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">More rows than one print holds.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.ConfirmationReport)]
        [ActionName(ApiActionName.Parish.PrintConfirmationReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentReport.PrintConfirmationReportSummary, Description = ParishSwaggerOperationDocs.SacramentReport.PrintConfirmationReportDescription)]
        public async Task<IActionResult> PrintConfirmationReport([FromQuery] ReportRangeQueryDTO query)
        {
            return ApiResultArgs(await service.PrintConfirmationReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the confirmation report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Confirmation Report.
        /// Request Flow: Client API GET -> SacramentReportController.ExportConfirmationReport() -> ISacramentReportService.ExportConfirmationReportAsync() -> Database.
        /// Validation Details: ReportRangeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 81.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentReportService.ExportConfirmationReportAsync().
        /// Response Details: The .xlsx file with status 200, or the ResultArgs envelope with 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="400">The range or the paging is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">More rows than one export holds.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.ConfirmationReport)]
        [ActionName(ApiActionName.Parish.ExportConfirmationReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentReport.ExportConfirmationReportSummary, Description = ParishSwaggerOperationDocs.SacramentReport.ExportConfirmationReportDescription)]
        public async Task<IActionResult> ExportConfirmationReport([FromQuery] ReportRangeQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportConfirmationReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the matrimony report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Matrimony Report grid.
        /// Request Flow: Client API GET -> SacramentReportController.GetMatrimonyReport() -> ISacramentReportService.GetMatrimonyReportAsync() -> Database.
        /// Validation Details: ReportRangeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 82.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentReportService.GetMatrimonyReportAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>One page of rows.</returns>
        /// <response code="200">One page of rows.</response>
        /// <response code="400">The range or the paging is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.MatrimonyReport)]
        [ActionName(ApiActionName.Parish.GetMatrimonyReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentReport.GetMatrimonyReportSummary, Description = ParishSwaggerOperationDocs.SacramentReport.GetMatrimonyReportDescription)]
        public async Task<IActionResult> GetMatrimonyReport([FromQuery] ReportRangeQueryDTO query)
        {
            return ApiResultArgs(await service.GetMatrimonyReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the matrimony report ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of the Matrimony Report.
        /// Request Flow: Client API GET -> SacramentReportController.PrintMatrimonyReport() -> ISacramentReportService.PrintMatrimonyReportAsync() -> Database.
        /// Validation Details: ReportRangeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 82.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentReportService.PrintMatrimonyReportAsync().
        /// Response Details: Standard ResultArgs holding a ReportPrintResult with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>The rows with the letterhead.</returns>
        /// <response code="200">The rows with the letterhead.</response>
        /// <response code="400">The range or the paging is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">More rows than one print holds.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.MatrimonyReport)]
        [ActionName(ApiActionName.Parish.PrintMatrimonyReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentReport.PrintMatrimonyReportSummary, Description = ParishSwaggerOperationDocs.SacramentReport.PrintMatrimonyReportDescription)]
        public async Task<IActionResult> PrintMatrimonyReport([FromQuery] ReportRangeQueryDTO query)
        {
            return ApiResultArgs(await service.PrintMatrimonyReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the matrimony report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Matrimony Report.
        /// Request Flow: Client API GET -> SacramentReportController.ExportMatrimonyReport() -> ISacramentReportService.ExportMatrimonyReportAsync() -> Database.
        /// Validation Details: ReportRangeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 82.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentReportService.ExportMatrimonyReportAsync().
        /// Response Details: The .xlsx file with status 200, or the ResultArgs envelope with 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="400">The range or the paging is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">More rows than one export holds.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.MatrimonyReport)]
        [ActionName(ApiActionName.Parish.ExportMatrimonyReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentReport.ExportMatrimonyReportSummary, Description = ParishSwaggerOperationDocs.SacramentReport.ExportMatrimonyReportDescription)]
        public async Task<IActionResult> ExportMatrimonyReport([FromQuery] ReportRangeQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportMatrimonyReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the bereavement and funeral report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Bereavement And Funeral Report grid.
        /// Request Flow: Client API GET -> SacramentReportController.GetFuneralReport() -> ISacramentReportService.GetFuneralReportAsync() -> Database.
        /// Validation Details: ReportRangeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 83.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentReportService.GetFuneralReportAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>One page of rows.</returns>
        /// <response code="200">One page of rows.</response>
        /// <response code="400">The range or the paging is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.FuneralReport)]
        [ActionName(ApiActionName.Parish.GetFuneralReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentReport.GetFuneralReportSummary, Description = ParishSwaggerOperationDocs.SacramentReport.GetFuneralReportDescription)]
        public async Task<IActionResult> GetFuneralReport([FromQuery] ReportRangeQueryDTO query)
        {
            return ApiResultArgs(await service.GetFuneralReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the bereavement and funeral report ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of the Bereavement And Funeral Report.
        /// Request Flow: Client API GET -> SacramentReportController.PrintFuneralReport() -> ISacramentReportService.PrintFuneralReportAsync() -> Database.
        /// Validation Details: ReportRangeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 83.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentReportService.PrintFuneralReportAsync().
        /// Response Details: Standard ResultArgs holding a ReportPrintResult with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>The rows with the letterhead.</returns>
        /// <response code="200">The rows with the letterhead.</response>
        /// <response code="400">The range or the paging is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">More rows than one print holds.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.FuneralReport)]
        [ActionName(ApiActionName.Parish.PrintFuneralReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentReport.PrintFuneralReportSummary, Description = ParishSwaggerOperationDocs.SacramentReport.PrintFuneralReportDescription)]
        public async Task<IActionResult> PrintFuneralReport([FromQuery] ReportRangeQueryDTO query)
        {
            return ApiResultArgs(await service.PrintFuneralReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the bereavement and funeral report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Bereavement And Funeral Report.
        /// Request Flow: Client API GET -> SacramentReportController.ExportFuneralReport() -> ISacramentReportService.ExportFuneralReportAsync() -> Database.
        /// Validation Details: ReportRangeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 83.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentReportService.ExportFuneralReportAsync().
        /// Response Details: The .xlsx file with status 200, or the ResultArgs envelope with 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="400">The range or the paging is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">More rows than one export holds.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.FuneralReport)]
        [ActionName(ApiActionName.Parish.ExportFuneralReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentReport.ExportFuneralReportSummary, Description = ParishSwaggerOperationDocs.SacramentReport.ExportFuneralReportDescription)]
        public async Task<IActionResult> ExportFuneralReport([FromQuery] ReportRangeQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportFuneralReportAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
