namespace CatholicConnect.DPCommon.Application.Services.CongregationParishView
{
    /// <summary>
    /// Business-logic implementation of ICongregationParishViewService for the DPCommon library (the read-only Religious Congregations page of the Parish portal, RC12).
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the page and logs failures; the parish and the diocese come from the token, never from the request; nothing is written.
    /// </summary>
    public class CongregationParishViewService(ICongregationParishViewRepository repository, UserContextData userContext, ILogger<CongregationParishViewService> logger): ICongregationParishViewService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the congregations related to the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Congregations tab (server-side paging, search, sort and type filter).
        /// Request Flow: ParishCongregationController.GetCongregations() -> CongregationParishViewService.GetCongregationsAsync() -> ICongregationParishViewRepository.GetCongregationsAsync().
        /// Validation Details: CongregationParishViewQueryDTOValidator ran before the action; the request must carry a user of a parish of a diocese.
        /// Business Logic: Passes the query on as given; related = an open parish link, a house or a work located in the parish.
        /// Repository Interaction: Calls ICongregationParishViewRepository.GetCongregationsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; Forbidden (a token of another portal); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and type filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetCongregationsAsync(CongregationParishViewQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (!HasParishUser())
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    result.ResultData = await repository.GetCongregationsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetParishCongregationsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the religious currently serving in the parish, its institutions or the works located in it.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Religious Serving Here tab (server-side paging, search, sort and type filter).
        /// Request Flow: ParishCongregationController.GetReligiousServing() -> CongregationParishViewService.GetReligiousServingAsync() -> ICongregationParishViewRepository.GetReligiousServingAsync().
        /// Validation Details: CongregationParishViewQueryDTOValidator ran before the action; the request must carry a user of a parish of a diocese.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls ICongregationParishViewRepository.GetReligiousServingAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; Forbidden (a token of another portal); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and type filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetReligiousServingAsync(CongregationParishViewQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (!HasParishUser())
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    result.ResultData = await repository.GetReligiousServingAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetParishReligiousServingFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one congregation related to the parish with its houses and works there.
        /// </summary>
        /// <remarks>
        /// Purpose: The View dialog of the Congregations tab.
        /// Request Flow: ParishCongregationController.GetCongregation() -> CongregationParishViewService.GetCongregationAsync() -> ICongregationParishViewRepository.GetCongregationAsync().
        /// Validation Details: The request must carry a user of a parish of a diocese.
        /// Business Logic: A presence that is not related to the parish (or of another diocese) answers NotFound.
        /// Repository Interaction: Calls ICongregationParishViewRepository.GetCongregationAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the view; UnAuthorized; Forbidden (a token of another portal); BadRequest (id below 1); NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The presence identifier.</param>
        /// <returns>ResultArgs containing the view.</returns>
        public async Task<ResultArgs> GetCongregationAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (!HasParishUser())
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else if (id <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    var view = await repository.GetCongregationAsync(id);
                    result.StatusCode = view is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = view is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = view;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetParishCongregationFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region Helpers

        /// <summary>
        /// Tells whether the request carries a user of a parish of a diocese (the scope of every read of the page).
        /// </summary>
        /// <returns>True when the user, the parish and the diocese are known.</returns>
        public bool HasParishUser()
        {
            return userContext.UserId > 0 && userContext.ParishId > 0 && userContext.DioceseId > 0;
        }

        #endregion Helpers
    }
}
