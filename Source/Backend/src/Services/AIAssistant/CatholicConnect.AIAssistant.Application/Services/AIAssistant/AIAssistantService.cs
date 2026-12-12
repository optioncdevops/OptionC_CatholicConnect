namespace CatholicConnect.AIAssistant.Application.Services.AIAssistant
{
    /// <summary>
    /// Business-logic implementation of IAIAssistantService for the portal side of the assistant.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses; the diocese, parish and user come only from UserContextData (the verified token), never from the request; shows only what the chat
    ///   panel needs (available or not, name, greeting, language) and never the reason, key, provider, model, budget or account id.
    /// </summary>
    public class AIAssistantService(IAIAssistantRepository repository, UserContextData userContext, ILogger<AIAssistantService> logger): IAIAssistantService
    {
        #region GET Methods

        /// <summary>
        /// Returns whether the assistant is available to the signed-in portal user.
        /// </summary>
        /// <remarks>
        /// Purpose: Decide whether the portal shows the assistant icon, and fill the chat panel's name, greeting and language.
        /// Request Flow: AIAssistantController.GetAIAssistantStatus() -> AIAssistantService.GetAIAssistantStatusAsync() -> IAIAssistantRepository.ResolveAccessAsync().
        /// Validation Details: The request must carry a user. There is no input: the diocese, parish and user are the claims of the verified token.
        /// Business Logic: A token with no diocese (an Acutis staff token) is answered "not available" without calling the database. Otherwise the procedure's reason code decides:
        /// Ok and LimitReached are available (the icon is shown and the chat shows the limit message later); NoAccount, Disabled, UserNotAllowed, NoKey, KeyInvalid and NoModel are not,
        /// with empty texts. The language is the user's language, else the account default, and en when it is automatic.
        /// Repository Interaction: Calls IAIAssistantRepository.ResolveAccessAsync() (AIAssistant.usp_Access_Resolve).
        /// Response Details: Success with "Data retrieved successfully." and the status; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing an AIAssistantStatusResult.</returns>
        public async Task<ResultArgs> GetAIAssistantStatusAsync()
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
                    var status = new AIAssistantStatusResult();
                    var accessRequest = AIChatPortal.BuildAccessRequest(userContext, null);
                    var access = accessRequest is null ? null : await repository.ResolveAccessAsync(accessRequest);
                    if (access is not null && (AIAssistantReason)access.ReasonCode is AIAssistantReason.Ok or AIAssistantReason.LimitReached)
                    {
                        string language = string.IsNullOrEmpty(access.UserLanguage) ? access.DefaultLanguage ?? string.Empty : access.UserLanguage;
                        status.IsAvailable = true;
                        status.AssistantName = access.AssistantName ?? string.Empty;
                        status.Greeting = access.Greeting ?? string.Empty;
                        status.Language = language is AIAssistantLanguage.English or AIAssistantLanguage.Spanish ? language : AIAssistantLanguage.English;
                    }

                    result.ResultData = status;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIAssistantLogMessages.StatusFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
