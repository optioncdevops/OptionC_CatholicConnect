namespace CatholicConnect.Donor.Application.Services.Dashboard
{
    /// <summary>
    /// Business-logic implementation of IDashboardService for the Donor microservice (PHASE.md 2.2, API-CONTRACT.md of phase 7).
    /// Service Responsibility:
    /// - Reads the dashboards and the notification bell through IDashboardRepository with the user and the organisation of UserContextData
    ///   (the legacy pages sent them from the browser), and answers "Data Retrieved Successfully." or a logged 500.
    /// </summary>
    public class DashboardService(IDashboardRepository repository, UserContextData userContext, ILogger<DashboardService> logger): IDashboardService
    {
        private const string DonorDashboardName = "Donor";

        private const string AdminDashboardName = "Admin";

        private const string SuperAdminDashboardName = "Super Admin";

        private const string NotificationsName = "Notifications";

        #region GET Methods

        /// <summary>
        /// Returns the Donor dashboard of the signed-in donor.
        /// </summary>
        /// <remarks>
        /// Purpose: The totals, recent donations, recent commitments and event invitations (legacy Donor.FetchDonorDashboardDetails).
        /// Request Flow: DashboardController.GetDonorDashboard() -> DashboardService.GetDonorDashboardAsync() -> IDashboardRepository.GetDonorDashboardAsync().
        /// Validation Details: None.
        /// Business Logic: The donor is UserContextData.UserId; empty lists are a success.
        /// Repository Interaction: Calls IDashboardRepository.GetDonorDashboardAsync() (Donor.usp_Dashboard_Manage ActionId 1).
        /// Response Details: Success "Data Retrieved Successfully." with a DonorDashboardResult; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the dashboard.</returns>
        public async Task<ResultArgs> GetDonorDashboardAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetDonorDashboardAsync(userContext.UserId);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.DashboardFailed, DonorDashboardName, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the Admin dashboard of the token's organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The funds, counts, events, top donors and chart (legacy Donor.GetAdminDashboardDetails).
        /// Request Flow: DashboardController.GetAdminDashboard() -> DashboardService.GetAdminDashboardAsync() -> IDashboardRepository.GetAdminDashboardAsync().
        /// Validation Details: None.
        /// Business Logic: The organisation is UserContextData.OrganizationId; empty lists and no next event are a success.
        /// Repository Interaction: Calls IDashboardRepository.GetAdminDashboardAsync() (Donor.usp_Dashboard_Manage ActionId 2).
        /// Response Details: Success "Data Retrieved Successfully." with an AdminDashboardResult; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the dashboard.</returns>
        public async Task<ResultArgs> GetAdminDashboardAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetAdminDashboardAsync(userContext.OrganizationId);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.DashboardFailed, AdminDashboardName, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the Super Admin organisation counters.
        /// </summary>
        /// <remarks>
        /// Purpose: Total Organizations Associated and Newly Joined Organizations (legacy dbo.GetSuperAdminDashboardDetails).
        /// Request Flow: DashboardController.GetSuperAdminDashboard() -> DashboardService.GetSuperAdminDashboardAsync() -> IDashboardRepository.GetSuperAdminDashboardAsync().
        /// Validation Details: None.
        /// Business Logic: None; the Super Admin works with no organisation scope.
        /// Repository Interaction: Calls IDashboardRepository.GetSuperAdminDashboardAsync() (Donor.usp_Dashboard_Manage ActionId 3).
        /// Response Details: Success "Data Retrieved Successfully." with a SuperAdminDashboardResult; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the counters.</returns>
        public async Task<ResultArgs> GetSuperAdminDashboardAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetSuperAdminDashboardAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.DashboardFailed, SuperAdminDashboardName, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the signed-in donor's notification bell.
        /// </summary>
        /// <remarks>
        /// Purpose: The 20 newest unread group invitations and their total count.
        /// Request Flow: DashboardController.GetNotifications() -> DashboardService.GetNotificationsAsync() -> IDashboardRepository.GetNotificationsAsync().
        /// Validation Details: None.
        /// Business Logic: The donor is UserContextData.UserId; no invitation is a success.
        /// Repository Interaction: Calls IDashboardRepository.GetNotificationsAsync() (Donor.usp_Dashboard_Manage ActionId 4).
        /// Response Details: Success "Data Retrieved Successfully." with a DashboardNotificationResult; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the notifications.</returns>
        public async Task<ResultArgs> GetNotificationsAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetNotificationsAsync(userContext.UserId);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.DashboardFailed, NotificationsName, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
