namespace CatholicConnect.Parish.API.Controllers.Report
{
    /// <summary>
    /// API controller for the member reports of the Parish microservice: Birthday Report (feature 72), Member Statistics (74), Parish Member (96) and Member Notes
    /// (77). Every action needs a signed-in user with a right on the report's feature (reading is the only action); the parish is the token's.
    /// Service Responsibility:
    /// - IMemberReportService returns ResultArgs; Print answers the rows with the letterhead and Export answers an .xlsx file (decision P74).
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.MemberReport.ControllerDescription)]
    public class MemberReportController(IMemberReportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the birthday report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Birthday Report grid.
        /// Request Flow: Client API GET -> MemberReportController.GetBirthdays() -> IMemberReportService.GetBirthdaysAsync() -> Database.
        /// Validation Details: ReportRangeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 72.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberReportService.GetBirthdaysAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>One page of rows.</returns>
        /// <response code="200">One page of rows.</response>
        /// <response code="400">The range or the paging is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.BirthdayReport)]
        [ActionName(ApiActionName.Parish.GetBirthdays)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MemberReport.GetBirthdaysSummary, Description = ParishSwaggerOperationDocs.MemberReport.GetBirthdaysDescription)]
        public async Task<IActionResult> GetBirthdays([FromQuery] ReportRangeQueryDTO query)
        {
            return ApiResultArgs(await service.GetBirthdaysAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the birthday report ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of the Birthday Report.
        /// Request Flow: Client API GET -> MemberReportController.PrintBirthdays() -> IMemberReportService.PrintBirthdaysAsync() -> Database.
        /// Validation Details: ReportRangeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 72.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberReportService.PrintBirthdaysAsync().
        /// Response Details: Standard ResultArgs holding a ReportPrintResult with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>The rows with the letterhead.</returns>
        /// <response code="200">The rows with the letterhead.</response>
        /// <response code="422">More rows than one print holds.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.BirthdayReport)]
        [ActionName(ApiActionName.Parish.PrintBirthdays)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MemberReport.PrintBirthdaysSummary, Description = ParishSwaggerOperationDocs.MemberReport.PrintBirthdaysDescription)]
        public async Task<IActionResult> PrintBirthdays([FromQuery] ReportRangeQueryDTO query)
        {
            return ApiResultArgs(await service.PrintBirthdaysAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the birthday report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Birthday Report.
        /// Request Flow: Client API GET -> MemberReportController.ExportBirthdays() -> IMemberReportService.ExportBirthdaysAsync() -> Database.
        /// Validation Details: ReportRangeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 72.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberReportService.ExportBirthdaysAsync().
        /// Response Details: The .xlsx file with status 200, or the ResultArgs envelope with 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="422">More rows than one export holds.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.BirthdayReport)]
        [ActionName(ApiActionName.Parish.ExportBirthdays)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MemberReport.ExportBirthdaysSummary, Description = ParishSwaggerOperationDocs.MemberReport.ExportBirthdaysDescription)]
        public async Task<IActionResult> ExportBirthdays([FromQuery] ReportRangeQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportBirthdaysAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the registered member report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Member Statistics grid.
        /// Request Flow: Client API GET -> MemberReportController.GetRegisteredMembers() -> IMemberReportService.GetRegisteredMembersAsync() -> Database.
        /// Validation Details: ReportRangeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 74.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberReportService.GetRegisteredMembersAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>One page of rows.</returns>
        /// <response code="200">One page of rows.</response>
        /// <response code="400">The range or the paging is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.MemberStatistics)]
        [ActionName(ApiActionName.Parish.GetRegisteredMembers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MemberReport.GetRegisteredMembersSummary, Description = ParishSwaggerOperationDocs.MemberReport.GetRegisteredMembersDescription)]
        public async Task<IActionResult> GetRegisteredMembers([FromQuery] ReportRangeQueryDTO query)
        {
            return ApiResultArgs(await service.GetRegisteredMembersAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the registered member report ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of the Member Statistics report.
        /// Request Flow: Client API GET -> MemberReportController.PrintRegisteredMembers() -> IMemberReportService.PrintRegisteredMembersAsync() -> Database.
        /// Validation Details: ReportRangeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 74.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberReportService.PrintRegisteredMembersAsync().
        /// Response Details: Standard ResultArgs holding a ReportPrintResult with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>The rows with the letterhead.</returns>
        /// <response code="200">The rows with the letterhead.</response>
        /// <response code="422">More rows than one print holds.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.MemberStatistics)]
        [ActionName(ApiActionName.Parish.PrintRegisteredMembers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MemberReport.PrintRegisteredMembersSummary, Description = ParishSwaggerOperationDocs.MemberReport.PrintRegisteredMembersDescription)]
        public async Task<IActionResult> PrintRegisteredMembers([FromQuery] ReportRangeQueryDTO query)
        {
            return ApiResultArgs(await service.PrintRegisteredMembersAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the registered member report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Member Statistics report.
        /// Request Flow: Client API GET -> MemberReportController.ExportRegisteredMembers() -> IMemberReportService.ExportRegisteredMembersAsync() -> Database.
        /// Validation Details: ReportRangeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 74.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberReportService.ExportRegisteredMembersAsync().
        /// Response Details: The .xlsx file with status 200, or the ResultArgs envelope with 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="422">More rows than one export holds.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.MemberStatistics)]
        [ActionName(ApiActionName.Parish.ExportRegisteredMembers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MemberReport.ExportRegisteredMembersSummary, Description = ParishSwaggerOperationDocs.MemberReport.ExportRegisteredMembersDescription)]
        public async Task<IActionResult> ExportRegisteredMembers([FromQuery] ReportRangeQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportRegisteredMembersAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the parish member report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Parish Member report grid.
        /// Request Flow: Client API GET -> MemberReportController.GetParishMembers() -> IMemberReportService.GetParishMembersAsync() -> Database.
        /// Validation Details: ParishMemberReportQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 96.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberReportService.GetParishMembersAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The filters, the paging, the search and the sort.</param>
        /// <returns>One page of rows.</returns>
        /// <response code="200">One page of rows.</response>
        /// <response code="400">A filter or the paging is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.ParishMemberReport)]
        [ActionName(ApiActionName.Parish.GetParishMembers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MemberReport.GetParishMembersSummary, Description = ParishSwaggerOperationDocs.MemberReport.GetParishMembersDescription)]
        public async Task<IActionResult> GetParishMembers([FromQuery] ParishMemberReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetParishMembersAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the parish member report ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of the Parish Member report.
        /// Request Flow: Client API GET -> MemberReportController.PrintParishMembers() -> IMemberReportService.PrintParishMembersAsync() -> Database.
        /// Validation Details: ParishMemberReportQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 96.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberReportService.PrintParishMembersAsync().
        /// Response Details: Standard ResultArgs holding a ReportPrintResult with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The filters, the search and the sort.</param>
        /// <returns>The rows with the letterhead.</returns>
        /// <response code="200">The rows with the letterhead.</response>
        /// <response code="422">More rows than one print holds.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.ParishMemberReport)]
        [ActionName(ApiActionName.Parish.PrintParishMembers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MemberReport.PrintParishMembersSummary, Description = ParishSwaggerOperationDocs.MemberReport.PrintParishMembersDescription)]
        public async Task<IActionResult> PrintParishMembers([FromQuery] ParishMemberReportQueryDTO query)
        {
            return ApiResultArgs(await service.PrintParishMembersAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the parish member report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Parish Member report.
        /// Request Flow: Client API GET -> MemberReportController.ExportParishMembers() -> IMemberReportService.ExportParishMembersAsync() -> Database.
        /// Validation Details: ParishMemberReportQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 96.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberReportService.ExportParishMembersAsync().
        /// Response Details: The .xlsx file with status 200, or the ResultArgs envelope with 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The filters, the search and the sort.</param>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="422">More rows than one export holds.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.ParishMemberReport)]
        [ActionName(ApiActionName.Parish.ExportParishMembers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MemberReport.ExportParishMembersSummary, Description = ParishSwaggerOperationDocs.MemberReport.ExportParishMembersDescription)]
        public async Task<IActionResult> ExportParishMembers([FromQuery] ParishMemberReportQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportParishMembersAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the member notes report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Member Notes grid.
        /// Request Flow: Client API GET -> MemberReportController.GetMemberNotes() -> IMemberReportService.GetMemberNotesAsync() -> Database.
        /// Validation Details: ReportRangeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 77.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberReportService.GetMemberNotesAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>One page of rows.</returns>
        /// <response code="200">One page of rows.</response>
        /// <response code="400">The range or the paging is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.MemberNotesReport)]
        [ActionName(ApiActionName.Parish.GetMemberNotes)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MemberReport.GetMemberNotesSummary, Description = ParishSwaggerOperationDocs.MemberReport.GetMemberNotesDescription)]
        public async Task<IActionResult> GetMemberNotes([FromQuery] ReportRangeQueryDTO query)
        {
            return ApiResultArgs(await service.GetMemberNotesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the member notes report ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of the Member Notes report.
        /// Request Flow: Client API GET -> MemberReportController.PrintMemberNotes() -> IMemberReportService.PrintMemberNotesAsync() -> Database.
        /// Validation Details: ReportRangeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 77.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberReportService.PrintMemberNotesAsync().
        /// Response Details: Standard ResultArgs holding a ReportPrintResult with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>The rows with the letterhead.</returns>
        /// <response code="200">The rows with the letterhead.</response>
        /// <response code="422">More rows than one print holds.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.MemberNotesReport)]
        [ActionName(ApiActionName.Parish.PrintMemberNotes)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MemberReport.PrintMemberNotesSummary, Description = ParishSwaggerOperationDocs.MemberReport.PrintMemberNotesDescription)]
        public async Task<IActionResult> PrintMemberNotes([FromQuery] ReportRangeQueryDTO query)
        {
            return ApiResultArgs(await service.PrintMemberNotesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the member notes report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Member Notes report.
        /// Request Flow: Client API GET -> MemberReportController.ExportMemberNotes() -> IMemberReportService.ExportMemberNotesAsync() -> Database.
        /// Validation Details: ReportRangeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 77.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberReportService.ExportMemberNotesAsync().
        /// Response Details: The .xlsx file with status 200, or the ResultArgs envelope with 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="422">More rows than one export holds.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.MemberNotesReport)]
        [ActionName(ApiActionName.Parish.ExportMemberNotes)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MemberReport.ExportMemberNotesSummary, Description = ParishSwaggerOperationDocs.MemberReport.ExportMemberNotesDescription)]
        public async Task<IActionResult> ExportMemberNotes([FromQuery] ReportRangeQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportMemberNotesAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
