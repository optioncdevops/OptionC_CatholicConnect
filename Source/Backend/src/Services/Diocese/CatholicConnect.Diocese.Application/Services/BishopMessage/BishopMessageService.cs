namespace CatholicConnect.Diocese.Application.Services.BishopMessage
{
    /// <summary>
    /// Business-logic implementation of IBishopMessageService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Bishop's Message page, maps the procedure result to messages and logs failures.
    /// </summary>
    public class BishopMessageService(IBishopMessageRepository repository, UserContextData userContext, ILogger<BishopMessageService> logger): IBishopMessageService
    {
        #region GET Methods

        /// <summary>
        /// Returns the Bishop's message of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Bishop's Message page.
        /// Request Flow: BishopMessageController.GetMessage() -> BishopMessageService.GetMessageAsync() -> IBishopMessageRepository.GetMessageAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A diocese with no message yet is a normal answer: an empty BishopMessageResult, not NotFound.
        /// Repository Interaction: Calls IBishopMessageRepository.GetMessageAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the message; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the message.</returns>
        public async Task<ResultArgs> GetMessageAsync()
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
                    result.ResultData = await repository.GetMessageAsync() ?? new BishopMessageResult();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetBishopMessageFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the Bishop's message of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Bishop's Message page.
        /// Request Flow: BishopMessageController.SaveMessage() -> BishopMessageService.SaveMessageAsync() -> IBishopMessageRepository.SaveMessageAsync().
        /// Validation Details: BishopMessageDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The message is rich text: it is sanitised with ConversionHelper.ToSafeRichText before the save (script, event attributes, javascript: links and styles are removed). A positive procedure result is "Saved Successfully."; saving the same text again succeeds.
        /// Repository Interaction: Calls IBishopMessageRepository.SaveMessageAsync().
        /// Response Details: Success with "Saved Successfully."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The message.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveMessageAsync(BishopMessageDTO input)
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
                    input.Message = ConversionHelper.ToSafeRichText(input.Message) ?? string.Empty;
                    int saved = await repository.SaveMessageAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Success, ErrorMessages.SavedSuccessfully) : (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SaveBishopMessageFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
