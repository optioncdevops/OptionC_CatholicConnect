namespace CatholicConnect.AIAssistant.Application.Services.AISecurity
{
    /// <summary>
    /// Business-logic implementation of IAISecurityService for the AI Security page.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses, maps every outcome of AIAssistant.usp_SecurityEvent_Manage to an explicit status code and a sentence-case message, and logs failures. A security event is never
    ///   deleted by staff. The staff user of a review is the signed-in user (in the repository). The excerpt of a blocked message is never written to a log.
    /// </summary>
    public class AISecurityService(IAISecurityRepository repository, UserContextData userContext, ILogger<AISecurityService> logger): IAISecurityService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the blocked requests, the newest first.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the AI Security page (server-side paging, sort, search and filters).
        /// Request Flow: AISecurityController.GetAISecurityEventList() -> AISecurityService.GetAISecurityEventListAsync() -> IAISecurityRepository.GetAISecurityEventListAsync().
        /// Validation Details: AISecurityEventQueryDTOValidator ran before the action (paging, sort column, portal, category, severity and date range); the request must carry a user.
        /// Business Logic: None; with no sort the newest request comes first. The search is contained in the user, the organization or the excerpt.
        /// Repository Interaction: Calls IAISecurityRepository.GetAISecurityEventListAsync() (AIAssistant.usp_SecurityEvent_Manage ActionId 2, one page and the total count in one call).
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The date range, the filters and the paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AISecurityEventListResult.</returns>
        public async Task<ResultArgs> GetAISecurityEventListAsync(AISecurityEventQueryDTO query)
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
                    query.Portal = ConversionHelper.TrimToNull(query.Portal);
                    result.ResultData = await repository.GetAISecurityEventListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AISecurityLogMessages.GetEventsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the totals, the categories and the top users of a date range.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the figures above the grid of the AI Security page.
        /// Request Flow: AISecurityController.GetAISecuritySummary() -> AISecurityService.GetAISecuritySummaryAsync() -> IAISecurityRepository.GetAISecuritySummaryAsync().
        /// Validation Details: AISecuritySummaryQueryDTOValidator ran before the action (portal and date range); the request must carry a user.
        /// Business Logic: None; the same date range and portal as the list.
        /// Repository Interaction: Calls IAISecurityRepository.GetAISecuritySummaryAsync() (AIAssistant.usp_SecurityEvent_Manage ActionId 3, three result sets in one call).
        /// Response Details: Success with "Data retrieved successfully." and the summary; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The date range and the portal.</param>
        /// <returns>ResultArgs containing the AISecuritySummaryResult.</returns>
        public async Task<ResultArgs> GetAISecuritySummaryAsync(AISecuritySummaryQueryDTO query)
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
                    query.Portal = ConversionHelper.TrimToNull(query.Portal);
                    result.ResultData = await repository.GetAISecuritySummaryAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AISecurityLogMessages.GetSummaryFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Marks a blocked request reviewed, or reopens it.
        /// </summary>
        /// <remarks>
        /// Purpose: The review of the AI Security page: staff mark a blocked request as looked at, with a note, or reopen it.
        /// Request Flow: AISecurityController.ReviewAISecurityEvent() -> AISecurityService.ReviewAISecurityEventAsync() -> IAISecurityRepository.ReviewAISecurityEventAsync().
        /// Validation Details: AISecurityReviewDTOValidator ran before the action (a positive id, a note of at most 300 characters); the request must carry a user.
        /// Business Logic: IsReviewed true marks the event reviewed, false reopens it; the signed-in user, the time and the note of the last action are kept. An event already in that state with the same
        /// note is not written and answers Success with "The blocked request is already in this state."
        /// Repository Interaction: Calls IAISecurityRepository.ReviewAISecurityEventAsync() (AIAssistant.usp_SecurityEvent_Manage ActionId 4).
        /// Response Details: Success with "Updated successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The event, the new state and the note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ReviewAISecurityEventAsync(AISecurityReviewDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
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
                    input.Note = ConversionHelper.TrimToNull(input.Note);
                    var reviewed = await repository.ReviewAISecurityEventAsync(input);
                    (result.StatusCode, result.StatusMessage) = reviewed.RowsAffected switch
                    {
                        > 0 => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        AISecurityOutcome.NoChange => (ErrorCodes.Success, AISecurityMessages.NoChange),
                        _ => (ErrorCodes.NotFound, AISecurityMessages.EventNotFound)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AISecurityLogMessages.ReviewFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
