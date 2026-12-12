namespace CatholicConnect.Parish.Application.Services.Prayer
{
    /// <summary>
    /// Business service of the prayer journal of the Parish microservice (Prayer page, feature 131).
    /// Service Responsibility:
    /// - Answers UnAuthorized without a signed-in user, returns the caller's own entries, maps the outcomes of the procedure to a status code and a catalog message, and logs and hides any exception.
    /// </summary>
    public class JournalService(IJournalRepository repository, UserContextData userContext, ILogger<JournalService> logger): IJournalService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the caller's journal entries.
        /// </summary>
        /// <remarks>
        /// Purpose: The entries list of the prayer journal.
        /// Request Flow: JournalController.GetJournalEntries() -> IJournalService.GetEntriesAsync() -> IJournalRepository.GetEntriesAsync().
        /// Validation Details: JournalQueryDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; the procedure lists only the caller's own entries.
        /// Repository Interaction: Calls IJournalRepository.GetEntriesAsync().
        /// Response Details: Status 200 with the page, 401 or 500.
        /// </remarks>
        /// <param name="query">The paging.</param>
        /// <returns>A ResultArgs holding a PagedResult of JournalEntryResult.</returns>
        public async Task<ResultArgs> GetEntriesAsync(JournalQueryDTO query)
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
                    result.ResultData = await repository.GetEntriesAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetJournalFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves an entry in the caller's journal.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Entry button of the prayer journal.
        /// Request Flow: JournalController.SaveJournalEntry() -> IJournalService.AddAsync() -> IJournalRepository.AddAsync().
        /// Validation Details: JournalEntryDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; a save that stores no row answers 500 with the save message.
        /// Repository Interaction: Calls IJournalRepository.AddAsync().
        /// Response Details: Status 201 with "Saved successfully." and the new identifier, 401 or 500.
        /// </remarks>
        /// <param name="input">The entry.</param>
        /// <returns>A ResultArgs with the new identifier.</returns>
        public async Task<ResultArgs> AddAsync(JournalEntryDTO input)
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
                    int id = (await repository.AddAsync(input)).Result;
                    (result.StatusCode, result.StatusMessage) = id > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed);
                    result.ResultData = id > 0 ? id : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ChangeJournalFailed, 0, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an entry of the caller's journal.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of a journal entry.
        /// Request Flow: JournalController.DeleteJournalEntry() -> IJournalService.DeleteAsync() -> IJournalRepository.DeleteAsync().
        /// Validation Details: None; an identifier below 1 answers 404 without reaching the repository.
        /// Business Logic: A caller without a user is refused; an entry that is not the caller's answers 404.
        /// Repository Interaction: Calls IJournalRepository.DeleteAsync().
        /// Response Details: Status 200 with "Deleted successfully.", 404, 401 or 500.
        /// </remarks>
        /// <param name="id">The entry identifier.</param>
        /// <returns>A ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAsync(int id)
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
                    bool deleted = id > 0 && (await repository.DeleteAsync(id)).Result > 0;
                    (result.StatusCode, result.StatusMessage) = deleted ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : (ErrorCodes.NotFound, ParishMessages.JournalEntryNotFound);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ChangeJournalFailed, id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
