namespace CatholicConnect.AIAssistant.Application.Services.AIFeedback
{
    /// <summary>
    /// Business-logic implementation of IAIFeedbackService for the AI Feedback page.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses, turns the inclusive date range of the request into the half-open range the procedure compares with, and logs failures. No result holds the question or the answer of a chat.
    /// </summary>
    public class AIFeedbackService(IAIFeedbackRepository repository, UserContextData userContext, ILogger<AIFeedbackService> logger): IAIFeedbackService
    {
        #region GET Methods

        /// <summary>
        /// Returns the summary of the ratings of a date range.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the cards above the AI Feedback lists: the thumbs, the helpful share, the ratings with a reason, the questions learned thanks to a thumbs up and the FAQ entries a thumbs down flagged.
        /// Request Flow: AIFeedbackController.GetAIFeedbackSummary() -> AIFeedbackService.GetAIFeedbackSummaryAsync() -> IAIFeedbackRepository.GetAIFeedbackSummaryAsync().
        /// Validation Details: AIFeedbackSummaryQueryDTOValidator ran before the action (both dates required, at most 400 days, kind of customer 1 or 2, portal diocese or parish); the request must carry a user.
        /// Business Logic: The first day becomes midnight and the last day becomes midnight after it (ConversionHelper.ToRangeStart and ToRangeEndExclusive), so the whole last day is included.
        /// Repository Interaction: Calls IAIFeedbackRepository.GetAIFeedbackSummaryAsync() (AIAssistant.usp_Feedback_Manage ActionId 1).
        /// Response Details: Success with "Data retrieved successfully." and the summary; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The date range and the filters.</param>
        /// <returns>ResultArgs containing the AIFeedbackSummaryResult.</returns>
        public async Task<ResultArgs> GetAIFeedbackSummaryAsync(AIFeedbackSummaryQueryDTO query)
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
                    result.ResultData = await repository.GetAIFeedbackSummaryAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIFeedbackLogMessages.GetSummaryFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the ratings.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the ratings grid of the AI Feedback page: who rated which answer, when, with the reason, never the chat text.
        /// Request Flow: AIFeedbackController.GetAIFeedbackList() -> AIFeedbackService.GetAIFeedbackListAsync() -> IAIFeedbackRepository.GetAIFeedbackListAsync().
        /// Validation Details: AIFeedbackListQueryDTOValidator ran before the action (both dates required, at most 400 days, rating 1 or 2, kind of customer, portal, sort column, paging); the request must carry a user.
        /// Business Logic: Same range conversion as the summary.
        /// Repository Interaction: Calls IAIFeedbackRepository.GetAIFeedbackListAsync() (AIAssistant.usp_Feedback_Manage ActionId 2, one page and the total count in one call).
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The date range, the filters and the paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AIFeedbackListResult.</returns>
        public async Task<ResultArgs> GetAIFeedbackListAsync(AIFeedbackListQueryDTO query)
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
                    result.ResultData = await repository.GetAIFeedbackListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIFeedbackLogMessages.GetListFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the questions the thumbs touched.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the learning grid of the AI Feedback page: which questions got thumbs, and whether they were learned, are blocked or wait.
        /// Request Flow: AIFeedbackController.GetAIFeedbackQuestionList() -> AIFeedbackService.GetAIFeedbackQuestionListAsync() -> IAIFeedbackRepository.GetAIFeedbackQuestionListAsync().
        /// Validation Details: AIFeedbackQuestionListQueryDTOValidator ran before the action (portal, status 1 to 3, sort column, paging); the request must carry a user.
        /// Business Logic: None beyond the user check; the samples are the screened, tenant-agnostic texts of the question statistic.
        /// Repository Interaction: Calls IAIFeedbackRepository.GetAIFeedbackQuestionListAsync() (AIAssistant.usp_Feedback_Manage ActionId 3, one page and the total count in one call).
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The filters and the paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AIFeedbackQuestionResult.</returns>
        public async Task<ResultArgs> GetAIFeedbackQuestionListAsync(AIFeedbackQuestionListQueryDTO query)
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
                    result.ResultData = await repository.GetAIFeedbackQuestionListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIFeedbackLogMessages.GetQuestionListFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
