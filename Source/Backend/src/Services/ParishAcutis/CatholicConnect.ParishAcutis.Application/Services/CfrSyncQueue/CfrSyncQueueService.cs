namespace CatholicConnect.ParishAcutis.Application.Services.CfrSyncQueue
{
    /// <summary>
    /// Business-logic implementation of ICfrSyncQueueService for the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the CFR Sync Queue page, reads and fills the queue through ICfrSyncQueueRepository, answers the background request of a save and logs failures.
    ///   The signed-in user is the one of UserContextData; no secret and no password is ever returned or logged.
    /// </summary>
    public class CfrSyncQueueService(ICfrSyncQueueRepository repository, UserContextData userContext, ILogger<CfrSyncQueueService> logger): ICfrSyncQueueService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the queue.
        /// </summary>
        /// <remarks>
        /// Purpose: The table of the CFR Sync Queue page.
        /// Request Flow: CfrSyncQueueController.GetCfrSyncQueue() -> CfrSyncQueueService.GetCfrSyncQueueAsync() -> ICfrSyncQueueRepository.GetCfrSyncQueueListAsync().
        /// Validation Details: CfrSyncQueueQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Paging, search, sort and the status filter happen in SQL.
        /// Repository Interaction: Calls ICfrSyncQueueRepository.GetCfrSyncQueueListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a PagedResult of CfrSyncQueueResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and status values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetCfrSyncQueueAsync(CfrSyncQueueQueryDTO query)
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
                    result.ResultData = await repository.GetCfrSyncQueueListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetCfrSyncQueueFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Queues one parish for the background CFR sync.
        /// </summary>
        /// <remarks>
        /// Purpose: The Queue button of the page.
        /// Request Flow: CfrSyncQueueController.QueueCfrSyncParish() -> CfrSyncQueueService.QueueCfrSyncParishAsync() -> ICfrSyncQueueRepository.AddCfrSyncQueueAsync().
        /// Validation Details: CfrSyncQueueParishDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A mission parish is queued as its main parish; an unknown or deleted parish answers NotFound.
        /// Repository Interaction: Calls ICfrSyncQueueRepository.AddCfrSyncQueueAsync().
        /// Response Details: Success with "Queued For CFR Sync."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The parish.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> QueueCfrSyncParishAsync(CfrSyncQueueParishDTO input)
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
                    int queued = await repository.AddCfrSyncQueueAsync(input.ParishId);
                    result.StatusCode = queued > 0 ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = queued > 0 ? ParishAcutisMessages.CfrSyncQueued : ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.QueueCfrSyncFailed, input.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Queues every live parish that was never accepted by CFR.
        /// </summary>
        /// <remarks>
        /// Purpose: The Queue Pending button of the page.
        /// Request Flow: CfrSyncQueueController.QueueCfrSyncPending() -> CfrSyncQueueService.QueueCfrSyncPendingAsync() -> ICfrSyncQueueRepository.AddPendingCfrSyncQueueAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: One set-based call; parishes already waiting are not queued twice.
        /// Repository Interaction: Calls ICfrSyncQueueRepository.AddPendingCfrSyncQueueAsync().
        /// Response Details: Success with "Pending Parishes Queued For CFR Sync." and the number queued; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the number of parishes queued.</returns>
        public async Task<ResultArgs> QueueCfrSyncPendingAsync()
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
                    result.ResultData = await repository.AddPendingCfrSyncQueueAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ParishAcutisMessages.CfrSyncPendingQueued;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.QueueCfrSyncFailed, 0, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Asks for a CFR sync of a parish in the background after a save.
        /// </summary>
        /// <remarks>
        /// Purpose: A save of a parish or of a user of a parish does not wait for CFR: it only writes a queue row.
        /// Request Flow: ParishService or UserService -> CfrSyncQueueService.QueueParishAfterSaveAsync() -> ICfrSyncQueueRepository.AddCfrSyncQueueAsync().
        /// Validation Details: None; the caller already saved.
        /// Business Logic: Never throws and never changes the answer of the save: a failure is logged and the parish can be queued again on the page.
        /// Repository Interaction: Calls ICfrSyncQueueRepository.AddCfrSyncQueueAsync().
        /// Response Details: True when a row was queued; false when the parish is unknown or deleted or the call failed (logged).
        /// </remarks>
        /// <param name="parishId">The parish (or mission parish) identifier.</param>
        /// <returns>True when the parish was queued.</returns>
        public async Task<bool> QueueParishAfterSaveAsync(int parishId)
        {
            try
            {
                return parishId > 0 && await repository.AddCfrSyncQueueAsync(parishId) > 0;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.CfrQueueAddFailed, parishId);
                return false;
            }
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Queues a given-up row again.
        /// </summary>
        /// <remarks>
        /// Purpose: The Retry icon of a given-up row.
        /// Request Flow: CfrSyncQueueController.RetryCfrSyncQueueItem() -> CfrSyncQueueService.RetryCfrSyncQueueItemAsync() -> ICfrSyncQueueRepository.RequeueCfrSyncQueueAsync().
        /// Validation Details: CfrSyncQueueRetryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Only a given-up row of a parish with no waiting row; anything else answers Conflict.
        /// Repository Interaction: Calls ICfrSyncQueueRepository.RequeueCfrSyncQueueAsync().
        /// Response Details: Success with "Queued Again For CFR Sync."; UnAuthorized; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The queue row.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RetryCfrSyncQueueItemAsync(CfrSyncQueueRetryDTO input)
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
                    int requeued = await repository.RequeueCfrSyncQueueAsync(input.Id);
                    result.StatusCode = requeued > 0 ? ErrorCodes.Success : ErrorCodes.Conflict;
                    result.StatusMessage = requeued > 0 ? ParishAcutisMessages.CfrSyncQueueRetried : ParishAcutisMessages.CfrSyncQueueNotRetryable;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.RetryCfrSyncQueueFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
