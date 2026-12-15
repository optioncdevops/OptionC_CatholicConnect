namespace CatholicConnect.AIAssistant.Application.Services.AICustomerReport
{
    /// <summary>
    /// Business-logic implementation of IAICustomerReportService for the AI Customer Report page.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses, turns the inclusive date range of the request into the half-open range the procedure compares with, and logs failures. A row never holds chat text.
    /// </summary>
    public class AICustomerReportService(IAICustomerReportRepository repository, UserContextData userContext, ILogger<AICustomerReportService> logger): IAICustomerReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the customers with their usage in a date range, with the totals of every matching customer.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the AI Customer Report page: every AI customer, also those with no usage, with its switch, users, tokens, key limit and last use.
        /// Request Flow: AICustomerReportController.GetAICustomerReport() -> AICustomerReportService.GetAICustomerReportAsync() -> IAICustomerReportRepository.GetAICustomerReportAsync().
        /// Validation Details: AICustomerReportQueryDTOValidator ran before the action (both dates required, at most 400 days, kind of customer 1 or 2, usage 1 or 2, sort column, paging); the request must carry a user.
        /// Business Logic: The first day becomes midnight and the last day becomes midnight after it (ConversionHelper.ToRangeStart and ToRangeEndExclusive), so the whole last day is included. The query object
        /// is request-scoped, so the service sets the converted dates on it.
        /// Repository Interaction: Calls IAICustomerReportRepository.GetAICustomerReportAsync() (AIAssistant.usp_CustomerReport_Manage ActionId 1: the page, the customer count and the totals row in one call).
        /// Response Details: Success with "Data retrieved successfully." and the page with its totals; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The date range, the filters and the paging columns.</param>
        /// <returns>ResultArgs containing the AICustomerReportPageResult.</returns>
        public async Task<ResultArgs> GetAICustomerReportAsync(AICustomerReportQueryDTO query)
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
                    result.ResultData = await repository.GetAICustomerReportAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AICustomerReportLogMessages.GetReportFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
