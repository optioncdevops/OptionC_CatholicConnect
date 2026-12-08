namespace CatholicConnect.JobPortal.API.Controllers.Notice
{
    /// <summary>
    /// The in-app notices of the signed-in account, posters and job seekers alike (phase JP5, PHASE.md F6, D5-11). Every action needs a Job Portal token; the
    /// procedure checks that the account is still current (401 otherwise) and reaches only the account's own notices.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.JobPortal)]
    [SwaggerTag(JobPortalSwaggerOperationDocs.Notice.ControllerDescription)]
    public class NoticeController(INoticeService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the notices of the signed-in account.
        /// </summary>
        /// <remarks>
        /// Purpose: The Notices page (D5-11). Request Flow: NoticeController.GetNotices() -> NoticeService.GetNoticesAsync() -> usp_Notice_Manage ActionId 4.
        /// Validation Details: NoticeQueryDTOValidator.
        /// </remarks>
        /// <param name="query">The unread filter and the paging.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The paging is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer current.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(HiringActionName.GetNotices)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Notice.GetNoticesSummary, Description = JobPortalSwaggerOperationDocs.Notice.GetNoticesDescription)]
        public async Task<IActionResult> GetNotices([FromQuery] NoticeQueryDTO query)
        {
            return ApiResultArgs(await service.GetNoticesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the number of unread notices of the signed-in account.
        /// </summary>
        /// <remarks>
        /// Purpose: The notice bell (D5-11). Request Flow: NoticeController.GetUnreadNoticeCount() -> NoticeService.GetUnreadNoticeCountAsync() -> usp_Notice_Manage ActionId 3.
        /// </remarks>
        /// <returns>The count.</returns>
        /// <response code="200">The count.</response>
        /// <response code="401">No valid token, or the account is no longer current.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(HiringActionName.GetUnreadNoticeCount)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Notice.GetUnreadNoticeCountSummary, Description = JobPortalSwaggerOperationDocs.Notice.GetUnreadNoticeCountDescription)]
        public async Task<IActionResult> GetUnreadNoticeCount()
        {
            return ApiResultArgs(await service.GetUnreadNoticeCountAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Marks one notice of the signed-in account read.
        /// </summary>
        /// <remarks>
        /// Purpose: A notice opened from the list (D5-11). Request Flow: NoticeController.MarkNoticeRead() -> NoticeService.MarkNoticeReadAsync() -> usp_Notice_Manage ActionId 1.
        /// </remarks>
        /// <param name="id">The notice id.</param>
        /// <returns>Marked.</returns>
        /// <response code="200">Marked.</response>
        /// <response code="401">No valid token, or the account is no longer current.</response>
        /// <response code="404">No such notice of the account.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(HiringActionName.MarkNoticeRead)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Notice.MarkNoticeReadSummary, Description = JobPortalSwaggerOperationDocs.Notice.MarkNoticeReadDescription)]
        public async Task<IActionResult> MarkNoticeRead([FromQuery] long id)
        {
            return ApiResultArgs(await service.MarkNoticeReadAsync(id), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Marks every unread notice of the signed-in account read.
        /// </summary>
        /// <remarks>
        /// Purpose: Mark All As Read (D5-11). Request Flow: NoticeController.MarkAllNoticesRead() -> NoticeService.MarkAllNoticesReadAsync() -> usp_Notice_Manage ActionId 2.
        /// </remarks>
        /// <returns>Marked.</returns>
        /// <response code="200">Marked.</response>
        /// <response code="401">No valid token, or the account is no longer current.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(HiringActionName.MarkAllNoticesRead)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Notice.MarkAllNoticesReadSummary, Description = JobPortalSwaggerOperationDocs.Notice.MarkAllNoticesReadDescription)]
        public async Task<IActionResult> MarkAllNoticesRead()
        {
            return ApiResultArgs(await service.MarkAllNoticesReadAsync(), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
