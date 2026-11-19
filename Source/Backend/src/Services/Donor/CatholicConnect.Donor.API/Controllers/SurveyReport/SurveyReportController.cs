namespace CatholicConnect.Donor.API.Controllers.SurveyReport
{
    /// <summary>
    /// API controller for the survey reports and answered details (legacy get-survey-questions, fetch-survey-report,
    /// fetch-default-survey-report and fetch-options-values, all without an organisation scope; D-B.15, D-B.17). Admin or SuperAdmin, re-checked
    /// on the server by DonorRoleAccessFilter; the procedure keeps every read in the caller's scope (the Admin's organisation, the default survey
    /// for the Admin's events, the SuperAdmin's default survey).
    /// Service Responsibility:
    /// - ISurveyReportService reads the picker, the summary and the respondents, builds the Excel export, and returns ResultArgs.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.SurveyReport.ControllerDescription)]
    [DonorRoleAccess(DonorRole.Admin, DonorRole.SuperAdmin)]
    public class SurveyReportController(ISurveyReportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the surveys of the report picker.
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey Name filter of Survey Report and Default Survey Report.
        /// Request Flow: Client API GET -> SurveyReportController.GetSurveys() -> ISurveyReportService.GetSurveysAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyReportService.GetSurveysAsync().
        /// Response Details: Standard ResultArgs holding a list of SurveyReportSurveyResult with status 200, 401, 403 or 500.
        /// </remarks>
        /// <returns>The surveys.</returns>
        /// <response code="200">The surveys.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is neither an Admin nor the SuperAdmin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetSurveys)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.SurveyReport.GetSurveysSummary, Description = DonorSwaggerOperationDocs.SurveyReport.GetSurveysDescription)]
        public async Task<IActionResult> GetSurveys()
        {
            return ApiResultArgs(await service.GetSurveysAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the summary of a survey in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The summary table of the reports and the questions of Survey Answered Details.
        /// Request Flow: Client API GET -> SurveyReportController.GetSummary() -> ISurveyReportService.GetSummaryAsync() -> Database.
        /// Validation Details: SurveyReportFilterDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyReportService.GetSummaryAsync().
        /// Response Details: Standard ResultArgs holding a SurveyReportSummaryResult with status 200, 400, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="filter">surveyId, eventId (optional), questionId (optional).</param>
        /// <returns>The summary.</returns>
        /// <response code="200">The summary.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is neither an Admin nor the SuperAdmin.</response>
        /// <response code="404">The survey is out of the caller's scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetSummary)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.SurveyReport.GetSummarySummary, Description = DonorSwaggerOperationDocs.SurveyReport.GetSummaryDescription)]
        public async Task<IActionResult> GetSummary([FromQuery] SurveyReportFilterDTO filter)
        {
            return ApiResultArgs(await service.GetSummaryAsync(filter), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the respondents of a survey in scope with their answers.
        /// </summary>
        /// <remarks>
        /// Purpose: The Name / Answer tables and the option filter.
        /// Request Flow: Client API GET -> SurveyReportController.GetRespondents() -> ISurveyReportService.GetRespondentsAsync() -> Database.
        /// Validation Details: SurveyRespondentQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyReportService.GetRespondentsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of SurveyRespondentResult with status 200, 400, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="query">pageNumber, pageSize, search (name prefix), sortBy (name, event), sortDescending, surveyId, eventId, questionId, optionId.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is neither an Admin nor the SuperAdmin.</response>
        /// <response code="404">The survey is out of the caller's scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetRespondents)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.SurveyReport.GetRespondentsSummary, Description = DonorSwaggerOperationDocs.SurveyReport.GetRespondentsDescription)]
        public async Task<IActionResult> GetRespondents([FromQuery] SurveyRespondentQueryDTO query)
        {
            return ApiResultArgs(await service.GetRespondentsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the report of a survey in scope as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel.
        /// Request Flow: Client API GET -> SurveyReportController.Export() -> ISurveyReportService.ExportAsync() -> Database and the workbook builder.
        /// Validation Details: SurveyReportFilterDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyReportService.ExportAsync().
        /// Response Details: The .xlsx file, or a ResultArgs with status 400, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="filter">surveyId, eventId (optional).</param>
        /// <returns>The file.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is neither an Admin nor the SuperAdmin.</response>
        /// <response code="404">The survey is out of the caller's scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.Export)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.SurveyReport.ExportSummary, Description = DonorSwaggerOperationDocs.SurveyReport.ExportDescription)]
        public async Task<IActionResult> Export([FromQuery] SurveyReportFilterDTO filter)
        {
            return ApiFileResultArgs(await service.ExportAsync(filter), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
