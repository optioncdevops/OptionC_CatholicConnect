namespace CatholicConnect.Parish.Application.Services.Prayer
{
    /// <summary>
    /// Business service of the member prayer wall of the Parish microservice (menu "Prayer Wall", feature 131).
    /// Service Responsibility:
    /// - Answers UnAuthorized without a signed-in user, maps every outcome of the procedure to a status code and a catalog message, and logs and hides any exception.
    /// </summary>
    public class PrayerWallService(IPrayerWallRepository repository, IAuthenticationService authentication, UserContextData userContext, ILogger<PrayerWallService> logger): IPrayerWallService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the intentions on the wall.
        /// </summary>
        /// <remarks>
        /// Purpose: The prayer wall of the member page.
        /// Request Flow: PrayerWallController.GetPrayerWall() -> IPrayerWallService.GetWallAsync() -> IPrayerWallRepository.GetWallAsync().
        /// Validation Details: PrayerWallQueryDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; the procedure scopes the list to the wall requests of the token's parish.
        /// Repository Interaction: Calls IPrayerWallRepository.GetWallAsync().
        /// Response Details: Status 200 with the page, 401 or 500.
        /// </remarks>
        /// <param name="query">The paging and the category filter.</param>
        /// <returns>A ResultArgs holding a PagedResult of PrayerWallItemResult.</returns>
        public async Task<ResultArgs> GetWallAsync(PrayerWallQueryDTO query)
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
                    result.ResultData = await repository.GetWallAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetPrayerWallFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the figures above the wall.
        /// </summary>
        /// <remarks>
        /// Purpose: The "intentions and prayers offered" line of the member page.
        /// Request Flow: PrayerWallController.GetPrayerWallSummary() -> IPrayerWallService.GetSummaryAsync() -> IPrayerWallRepository.GetSummaryAsync().
        /// Validation Details: None.
        /// Business Logic: A caller without a user is refused.
        /// Repository Interaction: Calls IPrayerWallRepository.GetSummaryAsync().
        /// Response Details: Status 200 with the counts, 401 or 500.
        /// </remarks>
        /// <returns>A ResultArgs holding a PrayerWallSummaryResult.</returns>
        public async Task<ResultArgs> GetSummaryAsync()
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
                    result.ResultData = await repository.GetSummaryAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetPrayerWallFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the caller's own prayer requests.
        /// </summary>
        /// <remarks>
        /// Purpose: The "My prayer requests" list of the member page.
        /// Request Flow: PrayerWallController.GetMyPrayerRequests() -> IPrayerWallService.GetMineAsync() -> IPrayerWallRepository.GetMineAsync().
        /// Validation Details: PrayerMineQueryDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; the procedure returns only the caller's own requests.
        /// Repository Interaction: Calls IPrayerWallRepository.GetMineAsync().
        /// Response Details: Status 200 with the page, 401 or 500.
        /// </remarks>
        /// <param name="query">The paging.</param>
        /// <returns>A ResultArgs holding a PagedResult of MyPrayerRequestResult.</returns>
        public async Task<ResultArgs> GetMineAsync(PrayerMineQueryDTO query)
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
                    result.ResultData = await repository.GetMineAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetPrayerWallFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a prayer request of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the request form of the member page.
        /// Request Flow: PrayerWallController.SavePrayerRequest() -> IPrayerWallService.AddAsync() -> IPrayerWallRepository.AddAsync().
        /// Validation Details: PrayerWallRequestDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; a request for the parish wall from a user without Read/Write on Prayer Requests is saved as PendingApproval (not on the wall until staff approve it) and answers the sent-for-approval message; a procedure result of zero or less is a failed save.
        /// Repository Interaction: Calls IPrayerWallRepository.AddAsync().
        /// Response Details: Status 201 with the new identifier, 401 or 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>A ResultArgs holding the new identifier with status 201.</returns>
        public async Task<ResultArgs> AddAsync(PrayerWallRequestDTO input)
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
                    // A request for the parish wall waits for approval, unless the poster is staff who may approve it (Read/Write on Prayer Requests); the other audiences are never public.
                    bool needsApproval = input.Audience == PrayerAudience.PrayerWall && (await authentication.CheckFeatureAccessAsync(ParishFeature.PrayerRequests, true)).StatusCode != ErrorCodes.Success;
                    var saved = await repository.AddAsync(input, needsApproval ? PrayerStatus.PendingApproval : PrayerStatus.Active);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, needsApproval ? ParishMessages.PrayerSentForApproval : ErrorMessages.SavedSuccessfully) : (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed);
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ChangePrayerWallFailed, 0, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Records that the caller prayed for an intention on the wall, or withdraws the earlier prayer.
        /// </summary>
        /// <remarks>
        /// Purpose: The "I prayed" button, a toggle: the first press records the prayer, the next withdraws it.
        /// Request Flow: PrayerWallController.PrayForRequest() -> IPrayerWallService.PrayAsync() -> IPrayerWallRepository.PrayAsync().
        /// Validation Details: None beyond the identifier; a missing one is not found.
        /// Business Logic: A caller without a user is refused; the procedure refuses an intention that is not on the wall (404) and toggles the prayer of the caller (recorded, then withdrawn).
        /// Repository Interaction: Calls IPrayerWallRepository.PrayAsync().
        /// Response Details: Status 200, 401, 404 or 500.
        /// </remarks>
        /// <param name="id">The request identifier.</param>
        /// <returns>A ResultArgs with status 200 or 404.</returns>
        public async Task<ResultArgs> PrayAsync(int id)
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
                    var outcome = id > 0 ? (PrayerOutcome)(await repository.PrayAsync(id)).Result : PrayerOutcome.NotFound;
                    (result.StatusCode, result.StatusMessage) = outcome switch
                    {
                        PrayerOutcome.Done => (ErrorCodes.Success, ParishMessages.PrayerPrayed),
                        PrayerOutcome.Withdrawn => (ErrorCodes.Success, ParishMessages.PrayerWithdrawn),
                        PrayerOutcome.NotFound or PrayerOutcome.NotAMember or PrayerOutcome.Conflict => (ErrorCodes.NotFound, ParishMessages.PrayerNotOnWall),
                        _ => (ErrorCodes.NotFound, ParishMessages.PrayerNotOnWall)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ChangePrayerWallFailed, id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Closes an active request of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: The close action of "My prayer requests".
        /// Request Flow: PrayerWallController.CloseMyPrayerRequest() -> IPrayerWallService.CloseAsync() -> IPrayerWallRepository.CloseAsync().
        /// Validation Details: None beyond the identifier; a missing one is not found.
        /// Business Logic: A caller without a user is refused; the procedure closes only the caller's own active request of the parish.
        /// Repository Interaction: Calls IPrayerWallRepository.CloseAsync().
        /// Response Details: Status 200, 401, 404 or 500.
        /// </remarks>
        /// <param name="id">The request identifier.</param>
        /// <returns>A ResultArgs with status 200 or 404.</returns>
        public async Task<ResultArgs> CloseAsync(int id)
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
                    var outcome = id > 0 ? (PrayerOutcome)(await repository.CloseAsync(id)).Result : PrayerOutcome.NotFound;
                    (result.StatusCode, result.StatusMessage) = outcome == PrayerOutcome.Done ? (ErrorCodes.Success, ParishMessages.PrayerRequestClosed) : (ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ChangePrayerWallFailed, id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a request of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the member who created the request.
        /// Request Flow: PrayerWallController.DeleteMyPrayerRequest() -> IPrayerWallService.DeleteAsync() -> IPrayerWallRepository.DeleteAsync().
        /// Validation Details: None beyond the identifier; a missing one is not found.
        /// Business Logic: A caller without a user is refused; the procedure deletes only the caller's own request of the parish.
        /// Repository Interaction: Calls IPrayerWallRepository.DeleteAsync().
        /// Response Details: Status 200, 401, 404 or 500.
        /// </remarks>
        /// <param name="id">The request identifier.</param>
        /// <returns>A ResultArgs with status 200 or 404.</returns>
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
                    var outcome = id > 0 ? (PrayerOutcome)(await repository.DeleteAsync(id)).Result : PrayerOutcome.NotFound;
                    (result.StatusCode, result.StatusMessage) = outcome == PrayerOutcome.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : (ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ChangePrayerWallFailed, id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
