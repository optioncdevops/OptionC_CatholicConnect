namespace CatholicConnect.Congregation.Application.Services.Presence
{
    /// <summary>
    /// Business-logic implementation of IPresenceService for the Congregation microservice (Congregation portal, read only: the diocese owns the presences).
    /// Service Responsibility:
    /// - Owns the ResultArgs of the Dioceses page; the scope is the token's.
    /// </summary>
    public class PresenceService(IPresenceRepository repository, UserContextData userContext, ILogger<PresenceService> logger): IPresenceService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the presences in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Dioceses page and the diocese drop-down of every module of the portal.
        /// Request Flow: PresenceController.GetPresences() -> PresenceService.GetPresenceListAsync() -> IPresenceRepository.GetPresenceListAsync().
        /// Validation Details: PresenceQueryDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: Passes the query on as given; the scope (congregation, province, Local Superior's house) comes from the token.
        /// Repository Interaction: Calls IPresenceRepository.GetPresenceListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and status values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetPresenceListAsync(PresenceQueryDTO query)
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
                AppLogger.LogError(logger, ex, CongregationLogMessages.GetPresencesFailed, userContext.UserId);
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
        /// Request Flow: PresenceController.GetPresence() -> PresenceService.GetPresenceByIdAsync() -> IPresenceRepository.GetPresenceByIdAsync().
        /// Validation Details: The request must carry a congregation account.
        /// Business Logic: A presence of another congregation, outside the province, or (Local Superior) not the presence of the house answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IPresenceRepository.GetPresenceByIdAsync().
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
                AppLogger.LogError(logger, ex, CongregationLogMessages.GetPresenceFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
