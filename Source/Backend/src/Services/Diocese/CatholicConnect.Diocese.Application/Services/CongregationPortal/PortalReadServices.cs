namespace CatholicConnect.Diocese.Application.Services.CongregationPortal
{
    /// <summary>
    /// Business-logic implementation of IPortalDashboardService for the Diocese microservice (Congregation portal).
    /// Service Responsibility:
    /// - Owns the ResultArgs of the dashboard; the scope is the token's (the repository reads it from UserContextData).
    /// </summary>
    public class PortalDashboardService(ICongregationPortalRepository repository, UserContextData userContext, ILogger<PortalDashboardService> logger): IPortalDashboardService
    {
        #region GET Methods

        /// <summary>
        /// Returns the dashboard counts in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Dashboard of the portal.
        /// Request Flow: PortalDashboardController.GetDashboard() -> PortalDashboardService.GetDashboardAsync() -> ICongregationPortalRepository.GetDashboardAsync().
        /// Validation Details: The request must carry a congregation account (CongregationAccessFilter checked it fresh).
        /// Business Logic: A Provincial sees the congregation or the province, a Local Superior the house; pending approvals are 0 until RC8.
        /// Repository Interaction: Calls ICongregationPortalRepository.GetDashboardAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a PortalDashboardResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing a PortalDashboardResult.</returns>
        public async Task<ResultArgs> GetDashboardAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetDashboardAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.GetDashboardFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }

    /// <summary>
    /// Business-logic implementation of IPortalPresenceService for the Diocese microservice (Congregation portal, read only: the diocese owns the presences).
    /// Service Responsibility:
    /// - Owns the ResultArgs of the Dioceses page; the scope is the token's.
    /// </summary>
    public class PortalPresenceService(ICongregationPortalRepository repository, UserContextData userContext, ILogger<PortalPresenceService> logger): IPortalPresenceService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the presences in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Dioceses page and the diocese drop-down of every module of the portal.
        /// Request Flow: PortalPresenceController.GetPresences() -> PortalPresenceService.GetPresenceListAsync() -> ICongregationPortalRepository.GetPresenceListAsync().
        /// Validation Details: PortalPresenceQueryDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: Passes the query on as given; the scope (congregation, province, Local Superior's house) comes from the token.
        /// Repository Interaction: Calls ICongregationPortalRepository.GetPresenceListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and status values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetPresenceListAsync(PortalPresenceQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetPresenceListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.GetPresencesFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one presence in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The presence card of the Dioceses page.
        /// Request Flow: PortalPresenceController.GetPresence() -> PortalPresenceService.GetPresenceByIdAsync() -> ICongregationPortalRepository.GetPresenceByIdAsync().
        /// Validation Details: The request must carry a congregation account.
        /// Business Logic: A presence of another congregation, outside the province, or (Local Superior) not the presence of the house answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls ICongregationPortalRepository.GetPresenceByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The presence identifier.</param>
        /// <returns>ResultArgs containing the presence.</returns>
        public async Task<ResultArgs> GetPresenceByIdAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var presence = await repository.GetPresenceByIdAsync(id);
                    result.StatusCode = presence is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = presence is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = presence;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.GetPresenceFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }

    /// <summary>
    /// Business-logic implementation of IPortalHouseService for the Diocese microservice (Congregation portal; RC6 builds the house picker, RC7 the house pages).
    /// Service Responsibility:
    /// - Owns the ResultArgs of the house options; the scope is the token's.
    /// </summary>
    public class PortalHouseService(ICongregationPortalRepository repository, UserContextData userContext, ILogger<PortalHouseService> logger): IPortalHouseService
    {
        #region GET Methods

        /// <summary>
        /// Returns the house types, the houses in scope and the parishes of a presence's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The house picker of the Users page (no presence) and the house / parish selects of the portal forms.
        /// Request Flow: PortalHouseController.GetHouseOptions() -> PortalHouseService.GetHouseOptionsAsync() -> ICongregationPortalRepository.GetHouseOptionsAsync().
        /// Validation Details: PortalHouseOptionQueryDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: Without a presence every active house in scope and no parish; a presence outside the scope gives empty houses and parishes.
        /// Repository Interaction: Calls ICongregationPortalRepository.GetHouseOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a PortalHouseOptionsResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The optional presence and parish name prefix.</param>
        /// <returns>ResultArgs containing a PortalHouseOptionsResult.</returns>
        public async Task<ResultArgs> GetHouseOptionsAsync(PortalHouseOptionQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetHouseOptionsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.GetHouseOptionsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
