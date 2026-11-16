namespace CatholicConnect.Parish.Application.Services.PastorMessage
{
    /// <summary>
    /// Business-logic implementation of IPastorMessageService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the pastor message (P56: plain text, one current message per parish; the legacy smallint key and duplicate-text check
    ///   are gone), maps the typed procedure outcome to catalog messages and explicit status codes, and logs failures; the parish and the user are the token's.
    /// </summary>
    public class PastorMessageService(IPastorMessageRepository repository, UserContextData userContext, ILogger<PastorMessageService> logger): IPastorMessageService
    {
        #region GET Methods

        /// <summary>
        /// Returns the pastor message of the parish with its last change.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pastor Message form.
        /// Request Flow: PastorMessageController.GetPastorMessage() -> PastorMessageService.GetMessageAsync() -> IPastorMessageRepository.GetAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A parish that has saved no message gets an empty message and no change date.
        /// Repository Interaction: Calls IPastorMessageRepository.GetAsync().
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
                    result.ResultData = await repository.GetAsync() ?? new PastorMessageResult();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetPastorMessageFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the pastor message of the parish (insert on the first save, update afterwards).
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Pastor Message form.
        /// Request Flow: PastorMessageController.SavePastorMessage() -> PastorMessageService.SaveMessageAsync() -> IPastorMessageRepository.SaveAsync().
        /// Validation Details: PastorMessageDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: One row per parish; maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IPastorMessageRepository.SaveAsync().
        /// Response Details: Success with "Saved Successfully."; UnAuthorized; NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The message.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveMessageAsync(PastorMessageDTO input)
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
                    var status = (PastorMessageSaveStatus)(await repository.SaveAsync(input)).Result;
                    (result.StatusCode, result.StatusMessage) = status == PastorMessageSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.SavedSuccessfully) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SavePastorMessageFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of Parish.usp_PastorMessage_Manage (save) to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(PastorMessageSaveStatus status)
        {
            return status switch
            {
                PastorMessageSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                PastorMessageSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
