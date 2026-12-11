namespace CatholicConnect.Parish.Application.Services.Prayer
{
    /// <summary>
    /// Business service of the staff prayer requests page of the Parish microservice (menu "Prayer Requests", feature 130).
    /// Service Responsibility:
    /// - Answers UnAuthorized without a signed-in user, maps every outcome of the procedures to a status code and a catalog message, and logs and hides any exception.
    ///   The right on the page (Read Only reads, Read/Write changes) is checked before the action by FeatureAccessFilter.
    /// </summary>
    public class PrayerRequestService(IPrayerRequestRepository repository, UserContextData userContext, ILogger<PrayerRequestService> logger): IPrayerRequestService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the prayer requests of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Prayer Requests list of the staff page.
        /// Request Flow: PrayerRequestController.GetPrayerRequests() -> IPrayerRequestService.GetListAsync() -> IPrayerRequestRepository.GetListAsync().
        /// Validation Details: PrayerRequestQueryDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; the requester is shown whatever the anonymous flag.
        /// Repository Interaction: Calls IPrayerRequestRepository.GetListAsync().
        /// Response Details: Status 200 with the page, 401 or 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>A ResultArgs holding a PagedResult of PrayerRequestListResult.</returns>
        public async Task<ResultArgs> GetListAsync(PrayerRequestQueryDTO query)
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
                    result.ResultData = await repository.GetListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetPrayerRequestsFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one prayer request of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The view of a request on the staff page.
        /// Request Flow: PrayerRequestController.GetPrayerRequest() -> IPrayerRequestService.GetByIdAsync() -> IPrayerRequestRepository.GetByIdAsync().
        /// Validation Details: None beyond the identifier; a missing one is not found.
        /// Business Logic: A caller without a user is refused; a request of another parish or a deleted one is not found.
        /// Repository Interaction: Calls IPrayerRequestRepository.GetByIdAsync().
        /// Response Details: Status 200 with the request, 401, 404 or 500.
        /// </remarks>
        /// <param name="id">The request identifier.</param>
        /// <returns>A ResultArgs holding a PrayerWallRequestResult, or status 404.</returns>
        public async Task<ResultArgs> GetByIdAsync(int id)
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
                    var row = id > 0 ? await repository.GetByIdAsync(id) : null;
                    (result.StatusCode, result.StatusMessage) = row is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                    result.ResultData = row;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetPrayerRequestsFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the prayer chain members.
        /// </summary>
        /// <remarks>
        /// Purpose: The prayer chain list of the staff page.
        /// Request Flow: PrayerRequestController.GetPrayerChainMembers() -> IPrayerRequestService.GetChainAsync() -> IPrayerRequestRepository.GetChainAsync().
        /// Validation Details: PrayerChainQueryDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused.
        /// Repository Interaction: Calls IPrayerRequestRepository.GetChainAsync().
        /// Response Details: Status 200 with the page, 401 or 500.
        /// </remarks>
        /// <param name="query">The paging and search.</param>
        /// <returns>A ResultArgs holding a PagedResult of PrayerChainMemberResult.</returns>
        public async Task<ResultArgs> GetChainAsync(PrayerChainQueryDTO query)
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
                    result.ResultData = await repository.GetChainAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetPrayerRequestsFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a member to the prayer chain.
        /// </summary>
        /// <remarks>
        /// Purpose: The add action of the prayer chain list.
        /// Request Flow: PrayerRequestController.SavePrayerChainMember() -> IPrayerRequestService.AddChainMemberAsync() -> IPrayerRequestRepository.AddChainMemberAsync().
        /// Validation Details: PrayerChainMemberDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; a member already in the chain is a conflict (409); a person who is not a live member of the parish is unprocessable (422).
        /// Repository Interaction: Calls IPrayerRequestRepository.AddChainMemberAsync().
        /// Response Details: Status 201 with the new identifier, 401, 409, 422 or 500.
        /// </remarks>
        /// <param name="input">The member.</param>
        /// <returns>A ResultArgs holding the new identifier with status 201, or 409 or 422.</returns>
        public async Task<ResultArgs> AddChainMemberAsync(PrayerChainMemberDTO input)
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
                    var saved = await repository.AddChainMemberAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0
                        ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully)
                        : (PrayerOutcome)saved.Result switch
                        {
                            PrayerOutcome.Conflict => (ErrorCodes.Conflict, ParishMessages.PrayerChainMemberExists),
                            PrayerOutcome.NotAMember => (ErrorCodes.UnprocessableEntity, ParishMessages.PrayerChainNotAMember),
                            PrayerOutcome.NotFound or PrayerOutcome.Done or PrayerOutcome.Withdrawn => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                            _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                        };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ChangePrayerRequestFailed, input.MemberId, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Sets the status of a prayer request.
        /// </summary>
        /// <remarks>
        /// Purpose: Hide, close or reopen a request.
        /// Request Flow: PrayerRequestController.UpdatePrayerRequestStatus() -> IPrayerRequestService.SetStatusAsync() -> IPrayerRequestRepository.SetStatusAsync().
        /// Validation Details: PrayerRequestStatusDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; a request that is not a live request of the parish is not found.
        /// Repository Interaction: Calls IPrayerRequestRepository.SetStatusAsync().
        /// Response Details: Status 200, 401, 404 or 500.
        /// </remarks>
        /// <param name="input">The request and its new status.</param>
        /// <returns>A ResultArgs with status 200 or 404.</returns>
        public async Task<ResultArgs> SetStatusAsync(PrayerRequestStatusDTO input)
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
                    var outcome = (PrayerOutcome)(await repository.SetStatusAsync(input)).Result;
                    (result.StatusCode, result.StatusMessage) = outcome == PrayerOutcome.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : (ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ChangePrayerRequestFailed, input.Id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sets whether a prayer request is included in the Mass intentions.
        /// </summary>
        /// <remarks>
        /// Purpose: The Mass intention switch of the staff page.
        /// Request Flow: PrayerRequestController.SetPrayerRequestMassIntention() -> IPrayerRequestService.SetMassIntentionAsync() -> IPrayerRequestRepository.SetMassIntentionAsync().
        /// Validation Details: PrayerRequestMassIntentionDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; a request that is not a live request of the parish is not found.
        /// Repository Interaction: Calls IPrayerRequestRepository.SetMassIntentionAsync().
        /// Response Details: Status 200, 401, 404 or 500.
        /// </remarks>
        /// <param name="input">The request and the flag.</param>
        /// <returns>A ResultArgs with status 200 or 404.</returns>
        public async Task<ResultArgs> SetMassIntentionAsync(PrayerRequestMassIntentionDTO input)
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
                    var outcome = (PrayerOutcome)(await repository.SetMassIntentionAsync(input)).Result;
                    (result.StatusCode, result.StatusMessage) = outcome == PrayerOutcome.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : (ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ChangePrayerRequestFailed, input.Id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) a prayer request.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the staff page.
        /// Request Flow: PrayerRequestController.DeletePrayerRequest() -> IPrayerRequestService.DeleteAsync() -> IPrayerRequestRepository.DeleteAsync().
        /// Validation Details: None beyond the identifier; a missing one is not found.
        /// Business Logic: A caller without a user is refused; a request that is not a live request of the parish is not found.
        /// Repository Interaction: Calls IPrayerRequestRepository.DeleteAsync().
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
                AppLogger.LogError(logger, ex, ParishLogMessages.ChangePrayerRequestFailed, id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Removes a member from the prayer chain.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of the prayer chain list.
        /// Request Flow: PrayerRequestController.DeletePrayerChainMember() -> IPrayerRequestService.RemoveChainMemberAsync() -> IPrayerRequestRepository.RemoveChainMemberAsync().
        /// Validation Details: None beyond the identifier; a missing one is not found.
        /// Business Logic: A caller without a user is refused; a chain row of another parish is not found.
        /// Repository Interaction: Calls IPrayerRequestRepository.RemoveChainMemberAsync().
        /// Response Details: Status 200, 401, 404 or 500.
        /// </remarks>
        /// <param name="id">The chain row identifier.</param>
        /// <returns>A ResultArgs with status 200 or 404.</returns>
        public async Task<ResultArgs> RemoveChainMemberAsync(int id)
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
                    var outcome = id > 0 ? (PrayerOutcome)(await repository.RemoveChainMemberAsync(id)).Result : PrayerOutcome.NotFound;
                    (result.StatusCode, result.StatusMessage) = outcome == PrayerOutcome.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : (ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ChangePrayerRequestFailed, id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
