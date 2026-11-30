namespace CatholicConnect.Donor.API.Controllers.Dashboard
{
    /// <summary>
    /// API controller for the home dashboards of the donor app (legacy FetchDonorDashboardDetails, GetAdminDashboardDetails and the
    /// notification bell, which took the user and the organisation from the browser; PHASE.md 2.2 of phase 7; the Super Admin counters were
    /// removed with the SuperAdmin role, script 070). Every action carries its own role (re-checked on the server by DonorRoleAccessFilter, which
    /// reads the last DonorRoleAccess of the endpoint): Donor for the Donor dashboard and the bell, Admin for the Admin dashboard. The user and
    /// the organisation are the token's.
    /// Service Responsibility:
    /// - IDashboardService reads the dashboards and returns ResultArgs.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.Dashboard.ControllerDescription)]
    public class DashboardController(IDashboardService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the Donor dashboard of the signed-in donor.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donor dashboard.
        /// Request Flow: Client API GET -> DashboardController.GetDonorDashboard() -> IDashboardService.GetDonorDashboardAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDashboardService.GetDonorDashboardAsync().
        /// Response Details: Standard ResultArgs holding a DonorDashboardResult with status 200, 401, 403 or 500.
        /// </remarks>
        /// <returns>The dashboard.</returns>
        /// <response code="200">The dashboard.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [DonorRoleAccess(DonorRole.Donor)]
        [ActionName(ApiActionName.Donor.GetDonorDashboard)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Dashboard.GetDonorDashboardSummary, Description = DonorSwaggerOperationDocs.Dashboard.GetDonorDashboardDescription)]
        public async Task<IActionResult> GetDonorDashboard()
        {
            return ApiResultArgs(await service.GetDonorDashboardAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the Admin dashboard of the token's organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Admin dashboard.
        /// Request Flow: Client API GET -> DashboardController.GetAdminDashboard() -> IDashboardService.GetAdminDashboardAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDashboardService.GetAdminDashboardAsync().
        /// Response Details: Standard ResultArgs holding an AdminDashboardResult with status 200, 401, 403 or 500.
        /// </remarks>
        /// <returns>The dashboard.</returns>
        /// <response code="200">The dashboard.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [DonorRoleAccess(DonorRole.Admin)]
        [ActionName(ApiActionName.Donor.GetAdminDashboard)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Dashboard.GetAdminDashboardSummary, Description = DonorSwaggerOperationDocs.Dashboard.GetAdminDashboardDescription)]
        public async Task<IActionResult> GetAdminDashboard()
        {
            return ApiResultArgs(await service.GetAdminDashboardAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the signed-in donor's notification bell.
        /// </summary>
        /// <remarks>
        /// Purpose: The unread group invitations of the bell.
        /// Request Flow: Client API GET -> DashboardController.GetNotifications() -> IDashboardService.GetNotificationsAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDashboardService.GetNotificationsAsync().
        /// Response Details: Standard ResultArgs holding a DashboardNotificationResult with status 200, 401, 403 or 500.
        /// </remarks>
        /// <returns>The notifications.</returns>
        /// <response code="200">The notifications.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [DonorRoleAccess(DonorRole.Donor)]
        [ActionName(ApiActionName.Donor.GetNotifications)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Dashboard.GetNotificationsSummary, Description = DonorSwaggerOperationDocs.Dashboard.GetNotificationsDescription)]
        public async Task<IActionResult> GetNotifications()
        {
            return ApiResultArgs(await service.GetNotificationsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
