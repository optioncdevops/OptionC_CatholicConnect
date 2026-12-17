namespace CatholicConnect.Parish.Application.Services.Dashboard
{
    /// <summary>
    /// Business-logic implementation of IDashboardService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs response of the dashboard and logs failures; the parish, the user and the role are the token's; the sections follow the role's
    ///   rights (decision P76); the logo and the banners are read under the service file root and the browser never receives a path.
    /// </summary>
    public class DashboardService(IDashboardRepository repository, IAnnouncementRepository announcementRepository, IParishSettingRepository settingRepository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<DashboardService> logger): IDashboardService
    {
        #region GET Methods

        /// <summary>
        /// Returns the dashboard of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the dashboard page.
        /// Request Flow: DashboardController.GetDashboard() -> DashboardService.GetDashboardAsync() -> IDashboardRepository.GetAsync(), IAnnouncementRepository.GetListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The procedure sends only the figures and sections the role may read; when the role may read the announcements, the latest
        /// DashboardLimits.MaxAnnouncements current ones the caller may see are added through the announcement procedure (its audience rule); for a parishioner of
        /// role 10 (ParishRoleIds.Member) the pastor's mobile is blanked (a private number; the pastor's e-mail and the parish's own phone and e-mail, its public
        /// contact, stay); the parish logo is attached (a missing file is logged and the page is shown without it).
        /// Repository Interaction: Calls IDashboardRepository.GetAsync() and, when allowed, IAnnouncementRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a DashboardResult; UnAuthorized; NotFound (the parish is gone); InternalServerError (logged).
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
                    var dashboard = await repository.GetAsync();
                    if (dashboard is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        if (userContext.RoleId == ParishRoleIds.Member)
                        {
                            dashboard.Parish.PastorMobile = null;
                        }

                        if (dashboard.Access.CanReadAnnouncements)
                        {
                            var page = await announcementRepository.GetListAsync(new AnnouncementQueryDTO { PageNumber = Constant.Paging.DefaultPageNumber, PageSize = DashboardLimits.MaxAnnouncements });
                            dashboard.Announcements = page.Items;
                        }

                        if (!await fileHandler.AttachLogoAsync(dashboard.Parish))
                        {
                            AppLogger.LogWarning(logger, null, ParishLogMessages.LogoFileMissing, userContext.ParishId);
                        }

                        result.ResultData = dashboard;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetDashboardFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one banner of the parish as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the banners on the dashboard (the dashboard right is enough; the General Settings right is not needed).
        /// Request Flow: DashboardController.GetDashboardBanner() -> DashboardService.GetBannerAsync() -> IParishSettingRepository.GetBannerFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; a banner of another parish, or a missing file (logged), answers NotFound.
        /// Repository Interaction: Calls IParishSettingRepository.GetBannerFileAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="bannerId">The banner identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetBannerAsync(int bannerId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (bannerId <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    var file = await settingRepository.GetBannerFileAsync(bannerId);
                    byte[]? content = file is null ? null : await fileHandler.GetFileAsync(ParishFilePaths.BannerFolder, file.StoredFileName);
                    if (file is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishLogMessages.BannerFileMissing, bannerId, userContext.ParishId);
                    }

                    if (file is null || content is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = new FileDownloadResult
                        {
                            Content = content,
                            ContentType = string.Equals(Path.GetExtension(file.StoredFileName), ParishSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? ParishFilePaths.PngContentType : ParishFilePaths.JpegContentType
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetDashboardBannerFailed, bannerId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the clock of the dashboard: the server time and the time zone of the parish's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the dashboard show the parish's own day, whatever the clock and the zone of the browser are.
        /// Request Flow: DashboardController.GetParishClock() -> DashboardService.GetParishClockAsync() -> IDashboardRepository.GetTimeZoneIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The time is the server's; the zone is null when the diocese has none (the client then uses the zone of the browser with the server time).
        /// Repository Interaction: Calls IDashboardRepository.GetTimeZoneIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a ParishClockResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the clock.</returns>
        public async Task<ResultArgs> GetParishClockAsync()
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
                    string? timeZoneId = await repository.GetTimeZoneIdAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = new ParishClockResult { UtcNow = DateTime.UtcNow, TimeZoneId = timeZoneId };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetParishClockFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
