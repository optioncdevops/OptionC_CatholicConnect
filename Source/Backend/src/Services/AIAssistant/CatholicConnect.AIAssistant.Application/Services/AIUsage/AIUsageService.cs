namespace CatholicConnect.AIAssistant.Application.Services.AIUsage
{
    /// <summary>
    /// Business-logic implementation of IAIUsageService for the AI Usage page.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses, turns the inclusive date range of the request into the half-open range the procedure compares with, and logs failures. A usage row never holds chat text.
    /// </summary>
    public class AIUsageService(IAIUsageRepository repository, UserContextData userContext, ILogger<AIUsageService> logger): IAIUsageService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the usage rows.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the usage grid of the AI Usage page (server-side paging, sort and filters).
        /// Request Flow: AIUsageController.GetAIUsageList() -> AIUsageService.GetAIUsageListAsync() -> IAIUsageRepository.GetAIUsageListAsync().
        /// Validation Details: AIUsageQueryDTOValidator ran before the action (paging and sort column, a date range of at most 400 days, the account and model filters positive, the status 1 to 3); the request must carry a user.
        /// Business Logic: The first day becomes midnight and the last day becomes midnight after it (ConversionHelper.ToRangeStart and ToRangeEndExclusive), so the whole last day is included. The query object
        /// is request-scoped, so the service sets the converted dates on it. No filter means the whole history, newest first.
        /// Repository Interaction: Calls IAIUsageRepository.GetAIUsageListAsync() (AIAssistant.usp_Usage_Manage ActionId 5, one page and the total count in one call).
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The filters, the date range and the paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AIUsageResult.</returns>
        public async Task<ResultArgs> GetAIUsageListAsync(AIUsageQueryDTO query)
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
                else
                {
                    query.DateFrom = ConversionHelper.ToRangeStart(query.DateFrom);
                    query.DateTo = ConversionHelper.ToRangeEndExclusive(query.DateTo);
                    result.ResultData = await repository.GetAIUsageListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIUsageLogMessages.GetUsageFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the usage per account for a date range, with the totals of every matching account.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the per-account summary of the AI Usage page: requests, weighted tokens, token savings and cache use.
        /// Request Flow: AIUsageController.GetAIUsageSummary() -> AIUsageService.GetAIUsageSummaryAsync() -> IAIUsageRepository.GetAIUsageSummaryAsync().
        /// Validation Details: AIUsageSummaryQueryDTOValidator ran before the action (paging, sort column, search text, a date range of at most 400 days); the request must carry a user.
        /// Business Logic: Same range conversion as the usage list. Usage is counted in tokens only: no price or cost is kept.
        /// Repository Interaction: Calls IAIUsageRepository.GetAIUsageSummaryAsync() (AIAssistant.usp_Usage_Manage ActionId 6: the page, the account count and the totals row in one call).
        /// Response Details: Success with "Data retrieved successfully." and the page with its totals; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The date range and the paging columns.</param>
        /// <returns>ResultArgs containing the AIUsageSummaryPageResult.</returns>
        public async Task<ResultArgs> GetAIUsageSummaryAsync(AIUsageSummaryQueryDTO query)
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
                else
                {
                    query.DateFrom = ConversionHelper.ToRangeStart(query.DateFrom);
                    query.DateTo = ConversionHelper.ToRangeEndExclusive(query.DateTo);
                    result.ResultData = await repository.GetAIUsageSummaryAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIUsageLogMessages.GetSummaryFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
