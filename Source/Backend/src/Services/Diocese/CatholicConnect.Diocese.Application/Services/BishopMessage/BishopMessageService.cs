namespace CatholicConnect.Diocese.Application.Services.BishopMessage
{
    /// <summary>
    /// Business-logic layer for the Bishop's message of the signed-in user's diocese and its version history.
    /// Service Responsibility:
    /// - Applies the business rules, writes the change summary from the real difference between two texts, and returns ResultArgs; the diocese and the user come from UserContextData.
    /// </summary>
    public class BishopMessageService(IBishopMessageRepository repository, UserContextData userContext, ILogger<BishopMessageService> logger): IBishopMessageService
    {
        #region GET Methods

        /// <summary>
        /// Returns the Bishop's message of the diocese with its current version.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Bishop's Message page.
        /// Request Flow: BishopMessageController.GetMessage() -> BishopMessageService.GetMessageAsync() -> IBishopMessageRepository.GetMessageAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A diocese with no message yet is a normal answer: an empty message, not NotFound.
        /// Repository Interaction: Calls IBishopMessageRepository.GetMessageAsync().
        /// Response Details: ResultArgs with a BishopMessageResult, UnAuthorized or InternalServerError.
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

        /// <summary>
        /// Returns one page of the version history of the Bishop's message, newest first.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Message History table.
        /// Request Flow: BishopMessageController.GetMessageHistory() -> BishopMessageService.GetMessageHistoryAsync() -> IBishopMessageRepository.GetMessageHistoryAsync().
        /// Validation Details: BishopMessageHistoryQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The diocese comes from the token; the page, search and filters are applied in SQL as they arrive.
        /// Repository Interaction: Calls IBishopMessageRepository.GetMessageHistoryAsync().
        /// Response Details: ResultArgs with a PagedResult of BishopMessageVersionRowResult, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMessageHistoryAsync(BishopMessageHistoryQueryDTO query)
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
                    result.ResultData = await repository.GetMessageHistoryAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetBishopMessageHistoryFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one saved version of the Bishop's message with its text.
        /// </summary>
        /// <remarks>
        /// Purpose: View a version and compare two versions.
        /// Request Flow: BishopMessageController.GetMessageVersion() -> BishopMessageService.GetMessageVersionAsync() -> IBishopMessageRepository.GetMessageVersionAsync().
        /// Validation Details: BishopMessageVersionQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The diocese comes from the token, so a version of another diocese is NoRecordFound.
        /// Repository Interaction: Calls IBishopMessageRepository.GetMessageVersionAsync().
        /// Response Details: ResultArgs with a BishopMessageVersionResult, NoRecordFound, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <param name="query">The version number.</param>
        /// <returns>ResultArgs containing the version.</returns>
        public async Task<ResultArgs> GetMessageVersionAsync(BishopMessageVersionQueryDTO query)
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
                    var version = await repository.GetMessageVersionAsync(query.VersionNo);
                    if (version is null)
                    {
                        result.StatusCode = ErrorCodes.NoRecordFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.ResultData = version;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetBishopMessageVersionFailed, query.VersionNo, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the Bishop's message of the diocese and records a version when the text changed.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Bishop's Message page.
        /// Request Flow: BishopMessageController.SaveMessage() -> BishopMessageService.SaveMessageAsync() -> IBishopMessageRepository.SaveMessageAsync().
        /// Validation Details: BishopMessageDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The text is sanitised; the change summary is worked out from the real difference in words between the current and the new text; saving the same text writes no new version; a newer version than the caller saw is a conflict.
        /// Repository Interaction: Calls IBishopMessageRepository.GetMessageAsync() and IBishopMessageRepository.SaveMessageAsync().
        /// Response Details: Success with "Saved Successfully."; Conflict; UnAuthorized; InternalServerError.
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
                    var current = await repository.GetMessageAsync();
                    string summary = DioceseMessages.BishopMessageCreatedSummary;
                    if (current is not null)
                    {
                        var oldWords = ConversionHelper.RichTextToText(current.Message).Split(' ', StringSplitOptions.RemoveEmptyEntries).GroupBy(word => word, StringComparer.OrdinalIgnoreCase).ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);
                        var newWords = ConversionHelper.RichTextToText(input.Message).Split(' ', StringSplitOptions.RemoveEmptyEntries).GroupBy(word => word, StringComparer.OrdinalIgnoreCase).ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);
                        int added = newWords.Sum(pair => Math.Max(0, pair.Value - oldWords.GetValueOrDefault(pair.Key)));
                        int removed = oldWords.Sum(pair => Math.Max(0, pair.Value - newWords.GetValueOrDefault(pair.Key)));
                        summary = added + removed == 0 ? DioceseMessages.BishopMessageFormattingSummary : string.Format(CultureInfo.InvariantCulture, DioceseMessages.BishopMessageChangedSummary, added, removed);
                    }

                    int saved = await repository.SaveMessageAsync(input, summary);
                    (result.StatusCode, result.StatusMessage) = saved switch
                    {
                        BishopMessageProcedureResult.Done or BishopMessageProcedureResult.UnchangedOrNotFound => (ErrorCodes.Success, ErrorMessages.SavedSuccessfully),
                        BishopMessageProcedureResult.Conflict => (ErrorCodes.Conflict, DioceseMessages.BishopMessageConflict),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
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

        /// <summary>
        /// Restores a saved version of the Bishop's message as a new version.
        /// </summary>
        /// <remarks>
        /// Purpose: Restore a version from the Message History.
        /// Request Flow: BishopMessageController.RestoreMessageVersion() -> BishopMessageService.RestoreMessageVersionAsync() -> IBishopMessageRepository.RestoreMessageVersionAsync().
        /// Validation Details: BishopMessageRestoreDTOValidator ran before the action; FeatureAccessFilter checked the Write right; the request must carry a user.
        /// Business Logic: Restoring never deletes history; it writes a new version of type Restored that names its source; a version that is already current changes nothing; a newer version than the caller saw is a conflict.
        /// Repository Interaction: Calls IBishopMessageRepository.RestoreMessageVersionAsync().
        /// Response Details: Success with "Restored Successfully."; NoRecordFound; Conflict; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The version to restore and the current version the caller saw.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RestoreMessageVersionAsync(BishopMessageRestoreDTO input)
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
                    string summary = string.Format(CultureInfo.InvariantCulture, DioceseMessages.BishopMessageRestoredSummary, input.VersionNo);
                    int restored = await repository.RestoreMessageVersionAsync(input, summary);
                    (result.StatusCode, result.StatusMessage) = restored switch
                    {
                        BishopMessageProcedureResult.Done => (ErrorCodes.Success, DioceseMessages.BishopMessageRestored),
                        BishopMessageProcedureResult.UnchangedOrNotFound => (ErrorCodes.NoRecordFound, ErrorMessages.NoRecordFound),
                        BishopMessageProcedureResult.Conflict => (ErrorCodes.Conflict, DioceseMessages.BishopMessageConflict),
                        BishopMessageProcedureResult.AlreadyCurrent => (ErrorCodes.Conflict, DioceseMessages.BishopMessageAlreadyCurrent),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.RestoreBishopMessageFailed, input.VersionNo, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
