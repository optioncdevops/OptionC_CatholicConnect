namespace CatholicConnect.DPCommon.Application.Services.CongregationFormation
{
    /// <summary>
    /// Business-logic implementation of ICongregationFormationService for the DPCommon library (the formation of the members of a congregation present in a diocese).
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the Formation tabs of both menus (read only), sets explicit status codes and catalog messages, and logs failures; the diocese comes
    ///   from the token, the type from the calling controller.
    /// </summary>
    public class CongregationFormationService(ICongregationFormationRepository repository, UserContextData userContext, ILogger<CongregationFormationService> logger): ICongregationFormationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the members of a presence who are in formation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Formation tab of the Congregation Details page (server-side paging, search, sort and stage filter).
        /// Request Flow: {Men|Women}CongregationFormationController.GetFormation() -> CongregationFormationService.GetListAsync() -> ICongregationFormationRepository.GetListAsync().
        /// Validation Details: CongregationFormationQueryDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: Passes the query on as given; the procedure applies the in-formation rule; a presence of another diocese or type gives an empty page.
        /// Repository Interaction: Calls ICongregationFormationRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort and stage filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetListAsync(CongregationType type, CongregationFormationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetListAsync(type, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationFormationFailed, query.PresenceId, type);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the formation history of one member.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Formation tab of the Member Details page (read only; Edit opens the person form).
        /// Request Flow: {Men|Women}CongregationFormationController.GetMemberFormation() -> CongregationFormationService.GetMemberHistoryAsync() ->
        /// ICongregationFormationRepository.GetMemberHistoryAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: A member of another diocese or type answers NotFound (RC3).
        /// Repository Interaction: Calls ICongregationFormationRepository.GetMemberHistoryAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the member with its rows; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The member identifier.</param>
        /// <returns>ResultArgs containing the member and the formation rows.</returns>
        public async Task<ResultArgs> GetMemberHistoryAsync(CongregationType type, int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var history = await repository.GetMemberHistoryAsync(type, id);
                    result.StatusCode = history is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = history is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = history;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationMemberFormationFailed, id, type);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the active formation stages of the type.
        /// </summary>
        /// <remarks>
        /// Purpose: The stage filter of the Formation tab.
        /// Request Flow: {Men|Women}CongregationFormationController.GetFormationStageOptions() -> CongregationFormationService.GetStageOptionsAsync() ->
        /// ICongregationFormationRepository.GetStageOptionsAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: Men: the men's stages including Diaconate; Women: the women's stages.
        /// Repository Interaction: Calls ICongregationFormationRepository.GetStageOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the stages; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <returns>ResultArgs containing the stages.</returns>
        public async Task<ResultArgs> GetStageOptionsAsync(CongregationType type)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetStageOptionsAsync(type);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationFormationStageOptionsFailed, type);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
