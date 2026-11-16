namespace CatholicConnect.Parish.API.Controllers.Report
{
    /// <summary>
    /// API controller for the family and ministry reports of the Parish microservice: Family Statistics (feature 73), the ministry members report (95, menu
    /// "Tags") and Parish Ministries (97). Every action needs a signed-in user with a right on the report's feature (reading is the only action); the parish is
    /// the token's.
    /// Service Responsibility:
    /// - IParishReportService returns ResultArgs; Print answers the rows with the letterhead and Export answers an .xlsx file (decision P74).
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.ParishReport.ControllerDescription)]
    public class ParishReportController(IParishReportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the lists of the family statistics filters.
        /// </summary>
        /// <remarks>
        /// Purpose: The Year and Parish Or Mission Parish selects of the Family Statistics.
        /// Request Flow: Client API GET -> ParishReportController.GetFamilyStatisticsOptions() -> IParishReportService.GetFamilyStatisticsOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on feature 73.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishReportService.GetFamilyStatisticsOptionsAsync().
        /// Response Details: Standard ResultArgs with status 200, 401, 403, 500.
        /// </remarks>
        /// <returns>The years and the churches.</returns>
        /// <response code="200">The years and the churches.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.FamilyStatistics)]
        [ActionName(ApiActionName.Parish.GetFamilyStatisticsOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishReport.GetFamilyStatisticsOptionsSummary, Description = ParishSwaggerOperationDocs.ParishReport.GetFamilyStatisticsOptionsDescription)]
        public async Task<IActionResult> GetFamilyStatisticsOptions()
        {
            return ApiResultArgs(await service.GetFamilyStatisticsOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the family statistics of a year.
        /// </summary>
        /// <remarks>
        /// Purpose: The Family Statistics grid and chart.
        /// Request Flow: Client API GET -> ParishReportController.GetFamilyStatistics() -> IParishReportService.GetFamilyStatisticsAsync() -> Database.
        /// Validation Details: FamilyStatisticsQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 73.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishReportService.GetFamilyStatisticsAsync().
        /// Response Details: Standard ResultArgs with status 200, 400, 401, 403, 422, 500.
        /// </remarks>
        /// <param name="query">The year and the church.</param>
        /// <returns>The months of the year.</returns>
        /// <response code="200">The months of the year.</response>
        /// <response code="400">The year or the church is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="422">The church is not of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.FamilyStatistics)]
        [ActionName(ApiActionName.Parish.GetFamilyStatistics)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishReport.GetFamilyStatisticsSummary, Description = ParishSwaggerOperationDocs.ParishReport.GetFamilyStatisticsDescription)]
        public async Task<IActionResult> GetFamilyStatistics([FromQuery] FamilyStatisticsQueryDTO query)
        {
            return ApiResultArgs(await service.GetFamilyStatisticsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the family statistics of a year ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of the Family Statistics.
        /// Request Flow: Client API GET -> ParishReportController.PrintFamilyStatistics() -> IParishReportService.PrintFamilyStatisticsAsync() -> Database.
        /// Validation Details: FamilyStatisticsQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 73.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishReportService.PrintFamilyStatisticsAsync().
        /// Response Details: Standard ResultArgs holding a ReportPrintResult with status 200, 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The year and the church.</param>
        /// <returns>The months with the letterhead.</returns>
        /// <response code="200">The months with the letterhead.</response>
        /// <response code="400">The year or the church is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">The church is not of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.FamilyStatistics)]
        [ActionName(ApiActionName.Parish.PrintFamilyStatistics)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishReport.PrintFamilyStatisticsSummary, Description = ParishSwaggerOperationDocs.ParishReport.PrintFamilyStatisticsDescription)]
        public async Task<IActionResult> PrintFamilyStatistics([FromQuery] FamilyStatisticsQueryDTO query)
        {
            return ApiResultArgs(await service.PrintFamilyStatisticsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the family statistics of a year as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Family Statistics.
        /// Request Flow: Client API GET -> ParishReportController.ExportFamilyStatistics() -> IParishReportService.ExportFamilyStatisticsAsync() -> Database.
        /// Validation Details: FamilyStatisticsQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 73.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishReportService.ExportFamilyStatisticsAsync().
        /// Response Details: The .xlsx file with status 200, or the ResultArgs envelope with 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The year and the church.</param>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="400">The year or the church is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">The church is not of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.FamilyStatistics)]
        [ActionName(ApiActionName.Parish.ExportFamilyStatistics)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishReport.ExportFamilyStatisticsSummary, Description = ParishSwaggerOperationDocs.ParishReport.ExportFamilyStatisticsDescription)]
        public async Task<IActionResult> ExportFamilyStatistics([FromQuery] FamilyStatisticsQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportFamilyStatisticsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the ministries of a kind for the ministry members report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Ministry select of the ministry members report.
        /// Request Flow: Client API GET -> ParishReportController.GetMinistryOptions() -> IParishReportService.GetMinistryOptionsAsync() -> Database.
        /// Validation Details: The service refuses an unknown kind; FeatureAccessFilter checks the right on feature 95.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishReportService.GetMinistryOptionsAsync().
        /// Response Details: Standard ResultArgs with status 200, 400, 401, 403, 500.
        /// </remarks>
        /// <param name="kind">The ministry kind (1 association, 2 council, 4 community).</param>
        /// <returns>The ministries.</returns>
        /// <response code="200">The ministries.</response>
        /// <response code="400">The kind is unknown.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.Tags)]
        [ActionName(ApiActionName.Parish.GetMinistryOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishReport.GetMinistryOptionsSummary, Description = ParishSwaggerOperationDocs.ParishReport.GetMinistryOptionsDescription)]
        public async Task<IActionResult> GetMinistryOptions([FromQuery] MinistryKind kind)
        {
            return ApiResultArgs(await service.GetMinistryOptionsAsync(kind), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the ministry members report.
        /// </summary>
        /// <remarks>
        /// Purpose: The ministry members report grid (the legacy Tags).
        /// Request Flow: Client API GET -> ParishReportController.GetMinistryMembers() -> IParishReportService.GetMinistryMembersAsync() -> Database.
        /// Validation Details: MinistryMemberReportQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 95.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishReportService.GetMinistryMembersAsync().
        /// Response Details: Standard ResultArgs with status 200, 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The kind, the ministry, the paging, the search and the sort.</param>
        /// <returns>One page of rows.</returns>
        /// <response code="200">One page of rows.</response>
        /// <response code="400">A filter or the paging is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.Tags)]
        [ActionName(ApiActionName.Parish.GetMinistryMembers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishReport.GetMinistryMembersSummary, Description = ParishSwaggerOperationDocs.ParishReport.GetMinistryMembersDescription)]
        public async Task<IActionResult> GetMinistryMembers([FromQuery] MinistryMemberReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetMinistryMembersAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the ministry members report ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of the ministry members report.
        /// Request Flow: Client API GET -> ParishReportController.PrintMinistryMembers() -> IParishReportService.PrintMinistryMembersAsync() -> Database.
        /// Validation Details: MinistryMemberReportQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 95.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishReportService.PrintMinistryMembersAsync().
        /// Response Details: Standard ResultArgs holding a ReportPrintResult with status 200, 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The kind, the ministry, the search and the sort.</param>
        /// <returns>The rows with the letterhead.</returns>
        /// <response code="200">The rows with the letterhead.</response>
        /// <response code="400">A filter is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The ministry is not of the parish, or the parish is gone.</response>
        /// <response code="422">More rows than one print holds.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.Tags)]
        [ActionName(ApiActionName.Parish.PrintMinistryMembers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishReport.PrintMinistryMembersSummary, Description = ParishSwaggerOperationDocs.ParishReport.PrintMinistryMembersDescription)]
        public async Task<IActionResult> PrintMinistryMembers([FromQuery] MinistryMemberReportQueryDTO query)
        {
            return ApiResultArgs(await service.PrintMinistryMembersAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the ministry members report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the ministry members report.
        /// Request Flow: Client API GET -> ParishReportController.ExportMinistryMembers() -> IParishReportService.ExportMinistryMembersAsync() -> Database.
        /// Validation Details: MinistryMemberReportQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 95.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishReportService.ExportMinistryMembersAsync().
        /// Response Details: The .xlsx file with status 200, or the ResultArgs envelope with 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The kind, the ministry, the search and the sort.</param>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="400">A filter is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The ministry is not of the parish, or the parish is gone.</response>
        /// <response code="422">More rows than one export holds.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.Tags)]
        [ActionName(ApiActionName.Parish.ExportMinistryMembers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishReport.ExportMinistryMembersSummary, Description = ParishSwaggerOperationDocs.ParishReport.ExportMinistryMembersDescription)]
        public async Task<IActionResult> ExportMinistryMembers([FromQuery] MinistryMemberReportQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportMinistryMembersAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the parish ministries report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Parish Ministries grid.
        /// Request Flow: Client API GET -> ParishReportController.GetMinistries() -> IParishReportService.GetMinistriesAsync() -> Database.
        /// Validation Details: MinistryReportQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 97.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishReportService.GetMinistriesAsync().
        /// Response Details: Standard ResultArgs with status 200, 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The kind, the paging, the search and the sort.</param>
        /// <returns>One page of rows.</returns>
        /// <response code="200">One page of rows.</response>
        /// <response code="400">A filter or the paging is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.ParishMinistryReport)]
        [ActionName(ApiActionName.Parish.GetMinistries)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishReport.GetMinistriesSummary, Description = ParishSwaggerOperationDocs.ParishReport.GetMinistriesDescription)]
        public async Task<IActionResult> GetMinistries([FromQuery] MinistryReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetMinistriesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the parish ministries report ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of the Parish Ministries report.
        /// Request Flow: Client API GET -> ParishReportController.PrintMinistries() -> IParishReportService.PrintMinistriesAsync() -> Database.
        /// Validation Details: MinistryReportQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 97.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishReportService.PrintMinistriesAsync().
        /// Response Details: Standard ResultArgs holding a ReportPrintResult with status 200, 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The kind, the search and the sort.</param>
        /// <returns>The rows with the letterhead.</returns>
        /// <response code="200">The rows with the letterhead.</response>
        /// <response code="400">A filter is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">More rows than one print holds.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.ParishMinistryReport)]
        [ActionName(ApiActionName.Parish.PrintMinistries)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishReport.PrintMinistriesSummary, Description = ParishSwaggerOperationDocs.ParishReport.PrintMinistriesDescription)]
        public async Task<IActionResult> PrintMinistries([FromQuery] MinistryReportQueryDTO query)
        {
            return ApiResultArgs(await service.PrintMinistriesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the parish ministries report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Parish Ministries report.
        /// Request Flow: Client API GET -> ParishReportController.ExportMinistries() -> IParishReportService.ExportMinistriesAsync() -> Database.
        /// Validation Details: MinistryReportQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 97.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishReportService.ExportMinistriesAsync().
        /// Response Details: The .xlsx file with status 200, or the ResultArgs envelope with 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The kind, the search and the sort.</param>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="400">A filter is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">More rows than one export holds.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.ParishMinistryReport)]
        [ActionName(ApiActionName.Parish.ExportMinistries)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishReport.ExportMinistriesSummary, Description = ParishSwaggerOperationDocs.ParishReport.ExportMinistriesDescription)]
        public async Task<IActionResult> ExportMinistries([FromQuery] MinistryReportQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportMinistriesAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
