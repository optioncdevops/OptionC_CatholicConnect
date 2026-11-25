namespace CatholicConnect.Diocese.API.Controllers.Report
{
    /// <summary>
    /// API controller for the general reports of the signed-in user's diocese in the Diocese microservice: the Directory (menu "Parish Details", feature 32), the Institute Report (feature 37, since RC9 the Congregation Report: these three actions keep working but no menu item links them) and
    /// the Pastor Transfer report (feature 44). Every report is a paged read; nothing is written to a file (the legacy saved a PDF in the public folder).
    /// Service Responsibility:
    /// - IReportService answers each report from the diocese of the token; the right on each report is checked per action by FeatureAccess.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Report.ControllerDescription)]
    public class ReportController(IReportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the parishes of the directory.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parishes tab of the Directory report.
        /// Request Flow: Client API GET -> ReportController.GetDirectoryParishes() -> IReportService.GetDirectoryParishListAsync() -> Database.
        /// Validation Details: ReportQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IReportService.GetDirectoryParishListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of DirectoryParishResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(DioceseFeature.DirectoryReport)]
        [ActionName(ApiActionName.Diocese.GetDirectoryParishes)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Report.GetDirectoryParishesSummary, Description = DioceseSwaggerOperationDocs.Report.GetDirectoryParishesDescription)]
        public async Task<IActionResult> GetDirectoryParishes([FromQuery] ReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetDirectoryParishListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the mission parishes of the directory.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Mission Parishes tab of the Directory report.
        /// Request Flow: Client API GET -> ReportController.GetDirectoryMissionParishes() -> IReportService.GetDirectoryMissionParishListAsync() -> Database.
        /// Validation Details: ReportQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IReportService.GetDirectoryMissionParishListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of DirectoryMissionParishResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(DioceseFeature.DirectoryReport)]
        [ActionName(ApiActionName.Diocese.GetDirectoryMissionParishes)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Report.GetDirectoryMissionParishesSummary, Description = DioceseSwaggerOperationDocs.Report.GetDirectoryMissionParishesDescription)]
        public async Task<IActionResult> GetDirectoryMissionParishes([FromQuery] ReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetDirectoryMissionParishListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the active associations of the directory.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Associations tab of the Directory report.
        /// Request Flow: Client API GET -> ReportController.GetDirectoryAssociations() -> IReportService.GetDirectoryAssociationListAsync() -> Database.
        /// Validation Details: ReportQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IReportService.GetDirectoryAssociationListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of DirectoryAssociationResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(DioceseFeature.DirectoryReport)]
        [ActionName(ApiActionName.Diocese.GetDirectoryAssociations)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Report.GetDirectoryAssociationsSummary, Description = DioceseSwaggerOperationDocs.Report.GetDirectoryAssociationsDescription)]
        public async Task<IActionResult> GetDirectoryAssociations([FromQuery] ReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetDirectoryAssociationListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the active communities of the directory.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Communities tab of the Directory report.
        /// Request Flow: Client API GET -> ReportController.GetDirectoryCommunities() -> IReportService.GetDirectoryCommunityListAsync() -> Database.
        /// Validation Details: ReportQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IReportService.GetDirectoryCommunityListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of DirectoryCommunityResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(DioceseFeature.DirectoryReport)]
        [ActionName(ApiActionName.Diocese.GetDirectoryCommunities)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Report.GetDirectoryCommunitiesSummary, Description = DioceseSwaggerOperationDocs.Report.GetDirectoryCommunitiesDescription)]
        public async Task<IActionResult> GetDirectoryCommunities([FromQuery] ReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetDirectoryCommunityListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the institutes of the report.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Institutes tab of the Institute report.
        /// Request Flow: Client API GET -> ReportController.GetInstituteReport() -> IReportService.GetInstituteReportListAsync() -> Database.
        /// Validation Details: ReportQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IReportService.GetInstituteReportListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of InstituteReportResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(DioceseFeature.CongregationReport)]
        [ActionName(ApiActionName.Diocese.GetInstituteReport)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Report.GetInstituteReportSummary, Description = DioceseSwaggerOperationDocs.Report.GetInstituteReportDescription)]
        public async Task<IActionResult> GetInstituteReport([FromQuery] ReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetInstituteReportListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the institute members of the report.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Members tab of the Institute report.
        /// Request Flow: Client API GET -> ReportController.GetInstituteMemberReport() -> IReportService.GetInstituteMemberReportListAsync() -> Database.
        /// Validation Details: InstituteMemberReportQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IReportService.GetInstituteMemberReportListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of InstituteMemberReportResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(DioceseFeature.CongregationReport)]
        [ActionName(ApiActionName.Diocese.GetInstituteMemberReport)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Report.GetInstituteMemberReportSummary, Description = DioceseSwaggerOperationDocs.Report.GetInstituteMemberReportDescription)]
        public async Task<IActionResult> GetInstituteMemberReport([FromQuery] InstituteMemberReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetInstituteMemberReportListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the institutions of the report.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Institutions tab of the Institute report.
        /// Request Flow: Client API GET -> ReportController.GetInstitutionReport() -> IReportService.GetInstitutionReportListAsync() -> Database.
        /// Validation Details: ReportQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IReportService.GetInstitutionReportListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of InstitutionReportResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(DioceseFeature.CongregationReport)]
        [ActionName(ApiActionName.Diocese.GetInstitutionReport)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Report.GetInstitutionReportSummary, Description = DioceseSwaggerOperationDocs.Report.GetInstitutionReportDescription)]
        public async Task<IActionResult> GetInstitutionReport([FromQuery] ReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetInstitutionReportListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the postings of the pastor transfer report.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Pastor Transfer report.
        /// Request Flow: Client API GET -> ReportController.GetPastorTransferReport() -> IReportService.GetPastorTransferReportListAsync() -> Database.
        /// Validation Details: PastorTransferReportQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IReportService.GetPastorTransferReportListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PastorTransferReportResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(DioceseFeature.PastorTransferReport)]
        [ActionName(ApiActionName.Diocese.GetPastorTransferReport)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Report.GetPastorTransferReportSummary, Description = DioceseSwaggerOperationDocs.Report.GetPastorTransferReportDescription)]
        public async Task<IActionResult> GetPastorTransferReport([FromQuery] PastorTransferReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetPastorTransferReportListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the parishes of the Parish filter of the pastor transfer report.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish filter of the Pastor Transfer report.
        /// Request Flow: Client API GET -> ReportController.GetPastorTransferReportOptions() -> IReportService.GetPastorTransferReportOptionsAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IReportService.GetPastorTransferReportOptionsAsync().
        /// Response Details: Standard ResultArgs holding the parishes (id and "Name, City") with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The parish options.</returns>
        /// <response code="200">The options.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(DioceseFeature.PastorTransferReport)]
        [ActionName(ApiActionName.Diocese.GetPastorTransferReportOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Report.GetPastorTransferReportOptionsSummary, Description = DioceseSwaggerOperationDocs.Report.GetPastorTransferReportOptionsDescription)]
        public async Task<IActionResult> GetPastorTransferReportOptions()
        {
            return ApiResultArgs(await service.GetPastorTransferReportOptionsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
