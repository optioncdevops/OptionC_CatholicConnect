namespace CatholicConnect.Diocese.Application.Services.Dashboard
{
    /// <summary>
    /// Business-logic implementation of IDashboardService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs response of the Dashboard page: it chooses the latest announcements through the announcement list (the one visibility rule), asks the dashboard procedure for the
    ///   rest and logs failures.
    /// </summary>
    public class DashboardService(IDashboardRepository repository, IAnnouncementRepository announcementRepository, UserContextData userContext, ILogger<DashboardService> logger): IDashboardService
    {
        #region GET Methods

        /// <summary>
        /// Returns the dashboard of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Dashboard page: the counts, the birthdays, the jubilees, the Bishop's message and the latest announcements.
        /// Request Flow: DashboardController.GetDashboard() -> DashboardService.GetDashboardAsync() -> IAnnouncementRepository.GetAnnouncementListAsync() and IDashboardRepository.GetDashboardAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the first page of the announcements the user may see (the visibility rule of Diocese.usp_Announcement_Manage, not written a second time), keeps the ones whose
        /// first day is today or earlier (UTC), at most five, then asks the dashboard procedure for the rest and for the text of those announcements and merges the two answers.
        /// Repository Interaction: Calls IAnnouncementRepository.GetAnnouncementListAsync() and IDashboardRepository.GetDashboardAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the dashboard; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the dashboard.</returns>
        public async Task<ResultArgs> GetDashboardAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var candidates = await announcementRepository.GetAnnouncementListAsync(new AnnouncementQueryDTO { PageNumber = 1, PageSize = DashboardLimits.AnnouncementCandidates });
                    var started = candidates.Items.Where(item => item.DateFrom.Date <= DateTime.UtcNow.Date).Take(DashboardLimits.Announcements).ToList();
                    var dashboard = await repository.GetDashboardAsync([.. started.Select(item => item.Id)]);
                    dashboard.Announcements =
                    [
                        .. started.Select(item => new DashboardAnnouncementResult
                        {
                            Id = item.Id,
                            Title = item.Title,
                            Content = dashboard.Announcements.FirstOrDefault(text => text.Id == item.Id)?.Content ?? string.Empty,
                            DateFrom = item.DateFrom,
                            DateTo = item.DateTo,
                            PostTo = item.PostTo
                        })
                    ];
                    result.ResultData = dashboard;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetDashboardFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
