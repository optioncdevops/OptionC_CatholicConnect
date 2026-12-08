namespace CatholicConnect.JobPortal.API.Controllers.Report
{
    /// <summary>
    /// The poster's reports of its unit (phase JP9, PHASE.md B3 to B6, D9-9 to D9-14, the Donor report shape: Get{X}Report one server page, Export{X}Report the
    /// same query as a file). Every action needs a Job Portal token of a current Poster (PosterAccessFilter); the procedure re-reads the unit from the token's
    /// account, so a job of another unit answers 404 "Job not found.". The exports answer the file through ApiFileResultArgs (a refusal stays JSON) and are rate
    /// limited per account (PublicRateLimit.ReportExportPolicy, D9-14) and to PublicRateLimit.ReportExportConcurrencyLimit at once per instance (the global limiter,
    /// review fix S4); the pages are rate limited per account (PublicRateLimit.ReportPagePolicy, review fix S3).
    /// </summary>
    [Authorize]
    [PosterAccess]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.JobPortal)]
    [SwaggerTag(JobPortalSwaggerOperationDocs.Report.ControllerDescription)]
    public class ReportController(IReportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the Job Report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Job Report tab (B3). Request Flow: ReportController.GetJobReport() -> ReportService.GetJobReportAsync() -> usp_Report_Manage ActionId 1.
        /// Validation Details: JobReportQueryDTOValidator.
        /// </remarks>
        /// <param name="query">The search, the filters, the sort and the paging.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">A filter, the sort or the paging is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="422">A filter breaks a rule.</response>
        /// <response code="429">Too many report pages of the account in a minute (PublicRateLimit.ReportPagePolicy).</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ReportActionName.GetJobReport)]
        [EnableRateLimiting(PublicRateLimit.ReportPagePolicy)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Report.GetJobReportSummary, Description = JobPortalSwaggerOperationDocs.Report.GetJobReportDescription)]
        public async Task<IActionResult> GetJobReport([FromQuery] JobReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetJobReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the Job Report of the same filter as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel of the Job Report (B3, D9-11, D9-12). Request Flow: ReportController.ExportJobReport() -> ReportService.ExportJobReportAsync() -> usp_Report_Manage ActionId 1.
        /// Validation Details: JobReportQueryDTOValidator.
        /// </remarks>
        /// <param name="query">The search, the filters and the sort (the page is ignored).</param>
        /// <returns>The workbook, or the refusal as JSON.</returns>
        /// <response code="200">The workbook (.xlsx).</response>
        /// <response code="400">A filter, the sort or the paging is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="422">A filter breaks a rule, or the export would hold more than 10,000 rows.</response>
        /// <response code="429">Too many exports of the account in a minute, or too many exports running at once on the instance.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ReportActionName.ExportJobReport)]
        [EnableRateLimiting(PublicRateLimit.ReportExportPolicy)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Report.ExportJobReportSummary, Description = JobPortalSwaggerOperationDocs.Report.ExportJobReportDescription)]
        public async Task<IActionResult> ExportJobReport([FromQuery] JobReportQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportJobReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the Applicant Report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Applicant Report tab (B4). Request Flow: ReportController.GetApplicantReport() -> ReportService.GetApplicantReportAsync() -> usp_Report_Manage ActionId 2.
        /// Validation Details: ApplicantReportQueryDTOValidator.
        /// </remarks>
        /// <param name="query">The job, the filters, the search, the sort and the paging.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">A filter, the sort or the paging is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">The job is not a job of the unit.</response>
        /// <response code="422">A filter breaks a rule.</response>
        /// <response code="429">Too many report pages of the account in a minute (PublicRateLimit.ReportPagePolicy).</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ReportActionName.GetApplicantReport)]
        [EnableRateLimiting(PublicRateLimit.ReportPagePolicy)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Report.GetApplicantReportSummary, Description = JobPortalSwaggerOperationDocs.Report.GetApplicantReportDescription)]
        public async Task<IActionResult> GetApplicantReport([FromQuery] ApplicantReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetApplicantReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the Applicant Report of the same filter as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel of the Applicant Report (B4, D9-10). Request Flow: ReportController.ExportApplicantReport() -> ReportService.ExportApplicantReportAsync() -> usp_Report_Manage ActionId 2.
        /// Validation Details: ApplicantReportQueryDTOValidator.
        /// </remarks>
        /// <param name="query">The job, the filters, the search and the sort (the page is ignored).</param>
        /// <returns>The workbook, or the refusal as JSON.</returns>
        /// <response code="200">The workbook (.xlsx).</response>
        /// <response code="400">A filter, the sort or the paging is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">The job is not a job of the unit.</response>
        /// <response code="422">A filter breaks a rule, or the export would hold more than 10,000 rows.</response>
        /// <response code="429">Too many exports of the account in a minute, or too many exports running at once on the instance.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ReportActionName.ExportApplicantReport)]
        [EnableRateLimiting(PublicRateLimit.ReportExportPolicy)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Report.ExportApplicantReportSummary, Description = JobPortalSwaggerOperationDocs.Report.ExportApplicantReportDescription)]
        public async Task<IActionResult> ExportApplicantReport([FromQuery] ApplicantReportQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportApplicantReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the Interview Report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Interview Report tab (B5). Request Flow: ReportController.GetInterviewReport() -> ReportService.GetInterviewReportAsync() -> usp_Report_Manage ActionId 3.
        /// Validation Details: InterviewReportQueryDTOValidator.
        /// </remarks>
        /// <param name="query">The start dates, the filters, the sort and the paging.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">A filter, the sort or the paging is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">The job is not a job of the unit.</response>
        /// <response code="422">A filter breaks a rule.</response>
        /// <response code="429">Too many report pages of the account in a minute (PublicRateLimit.ReportPagePolicy).</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ReportActionName.GetInterviewReport)]
        [EnableRateLimiting(PublicRateLimit.ReportPagePolicy)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Report.GetInterviewReportSummary, Description = JobPortalSwaggerOperationDocs.Report.GetInterviewReportDescription)]
        public async Task<IActionResult> GetInterviewReport([FromQuery] InterviewReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetInterviewReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the Interview Report of the same filter as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel of the Interview Report (B5, D9-13). Request Flow: ReportController.ExportInterviewReport() -> ReportService.ExportInterviewReportAsync() -> usp_Report_Manage ActionId 3.
        /// Validation Details: InterviewReportQueryDTOValidator.
        /// </remarks>
        /// <param name="query">The start dates, the filters and the sort (the page is ignored).</param>
        /// <returns>The workbook, or the refusal as JSON.</returns>
        /// <response code="200">The workbook (.xlsx).</response>
        /// <response code="400">A filter, the sort or the paging is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">The job is not a job of the unit.</response>
        /// <response code="422">A filter breaks a rule, or the export would hold more than 10,000 rows.</response>
        /// <response code="429">Too many exports of the account in a minute, or too many exports running at once on the instance.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ReportActionName.ExportInterviewReport)]
        [EnableRateLimiting(PublicRateLimit.ReportExportPolicy)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Report.ExportInterviewReportSummary, Description = JobPortalSwaggerOperationDocs.Report.ExportInterviewReportDescription)]
        public async Task<IActionResult> ExportInterviewReport([FromQuery] InterviewReportQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportInterviewReportAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
