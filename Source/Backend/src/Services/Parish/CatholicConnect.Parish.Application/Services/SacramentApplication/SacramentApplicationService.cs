namespace CatholicConnect.Parish.Application.Services.SacramentApplication
{
    /// <summary>
    /// Business-logic implementation of ISacramentApplicationService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the sacrament applications, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs
    ///   failures; the parish, the applicant and the decider are the token's, never values of the request. The rules of who may apply for whom (the Head of Family,
    ///   a member of the family, not received, the order, one open application) are the procedure's (script 902).
    /// </summary>
    public class SacramentApplicationService(ISacramentApplicationRepository repository, UserContextData userContext, ILogger<SacramentApplicationService> logger): ISacramentApplicationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the applications of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sacrament Applications tab of New Registrations.
        /// Request Flow: SacramentApplicationController.GetSacramentApplications() -> SacramentApplicationService.GetApplicationsAsync() -> ISacramentApplicationRepository.GetListAsync().
        /// Validation Details: SacramentApplicationQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; the newest first (sortBy "requestedAt" ascending reverses it).
        /// Repository Interaction: Calls ISacramentApplicationRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, the search and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetApplicationsAsync(SacramentApplicationQueryDTO query)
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetSacramentApplicationsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the signed-in member's applications: the family's for its head, the own for another member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sacrament Applications page of the Member Portal.
        /// Request Flow: MySacramentApplicationController.GetMySacramentApplications() -> SacramentApplicationService.GetMyApplicationsAsync() -> ISacramentApplicationRepository.GetMyListAsync().
        /// Validation Details: SacramentApplicationQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The rows are those of the caller's family (the procedure finds it from the token's user); the newest first.
        /// Repository Interaction: Calls ISacramentApplicationRepository.GetMyListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, the search and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMyApplicationsAsync(SacramentApplicationQueryDTO query)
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
                    result.ResultData = await repository.GetMyListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMySacramentApplicationsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns whether the signed-in member heads the family and the members the head may apply for.
        /// </summary>
        /// <remarks>
        /// Purpose: The New Application form of the Member Portal (a preview of the rules; the add is checked again by the procedure).
        /// Request Flow: MySacramentApplicationController.GetMySacramentApplicationOptions() -> SacramentApplicationService.GetMyOptionsAsync() -> ISacramentApplicationRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The members come with what each received and has open, so the form offers only the sacraments that may be applied for.
        /// Repository Interaction: Calls ISacramentApplicationRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the options; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the options.</returns>
        public async Task<ResultArgs> GetMyOptionsAsync()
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
                    result.ResultData = await repository.GetOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetSacramentApplicationOptionsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves an application of the signed-in Head of Family.
        /// </summary>
        /// <remarks>
        /// Purpose: The New Application form of the Member Portal.
        /// Request Flow: MySacramentApplicationController.AddMySacramentApplication() -> SacramentApplicationService.AddApplicationAsync() -> ISacramentApplicationRepository.AddAsync().
        /// Validation Details: SacramentApplicationDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id; Forbidden for a member who is not the head; NotFound for a member who is not of the
        /// head's family (or is the head, archived or deceased); Conflict when the sacrament was received or an application is open; UnprocessableEntity when
        /// Baptism (or First Holy Communion for Confirmation) is not received yet. The parish Admins and Pastors are notified by the procedure.
        /// Repository Interaction: Calls ISacramentApplicationRepository.AddAsync().
        /// Response Details: Created with "Application Sent Successfully." and the new id; UnAuthorized; Forbidden; NotFound; Conflict; UnprocessableEntity;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The member, the sacrament, the preferred date and the notes.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddApplicationAsync(SacramentApplicationDTO input)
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
                    var saved = await repository.AddAsync(input);
                    if (saved.Result > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ParishMessages.SacramentApplicationSent;
                        result.ResultData = saved.Result;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = (SacramentApplicationSaveStatus)saved.Result == SacramentApplicationSaveStatus.NotFound
                            ? (ErrorCodes.NotFound, ParishMessages.SacramentApplicationMemberNotFound)
                            : MapRefusal((SacramentApplicationSaveStatus)saved.Result, ErrorMessages.SaveFailed);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveSacramentApplicationFailed, input.MemberId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Approves a pending application of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve action of the Sacrament Applications tab (the page then opens the register form with the member).
        /// Request Flow: SacramentApplicationController.ApproveSacramentApplication() -> SacramentApplicationService.ApproveAsync() -> ISacramentApplicationRepository.DecideAsync().
        /// Validation Details: SacramentApplicationDecisionDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: NotFound for an application of another parish, Conflict when it was already decided or the sacrament is
        /// recorded by now; the head is notified.
        /// Repository Interaction: Calls ISacramentApplicationRepository.DecideAsync() with SacramentApplicationState.Approved.
        /// Response Details: Success with "Application Approved Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The application and an optional note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ApproveAsync(SacramentApplicationDecisionDTO input)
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
                    var saved = await repository.DecideAsync(input, SacramentApplicationState.Approved);
                    (result.StatusCode, result.StatusMessage) = (SacramentApplicationSaveStatus)saved.Result == SacramentApplicationSaveStatus.Done
                        ? (ErrorCodes.Success, ParishMessages.SacramentApplicationApproved)
                        : MapRefusal((SacramentApplicationSaveStatus)saved.Result, ErrorMessages.SaveFailed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DecideSacramentApplicationFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Rejects a pending application of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reject action of the Sacrament Applications tab.
        /// Request Flow: SacramentApplicationController.RejectSacramentApplication() -> SacramentApplicationService.RejectAsync() -> ISacramentApplicationRepository.DecideAsync().
        /// Validation Details: SacramentApplicationRejectDTOValidator ran before the action (the reason is required); the request must carry a user.
        /// Business Logic: As for an approval (a recorded sacrament does not stop a rejection); the head is notified with the reason.
        /// Repository Interaction: Calls ISacramentApplicationRepository.DecideAsync() with SacramentApplicationState.Rejected.
        /// Response Details: Success with "Application Rejected Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The application and the reason of the rejection.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RejectAsync(SacramentApplicationRejectDTO input)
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
                    var saved = await repository.DecideAsync(input, SacramentApplicationState.Rejected);
                    (result.StatusCode, result.StatusMessage) = (SacramentApplicationSaveStatus)saved.Result == SacramentApplicationSaveStatus.Done
                        ? (ErrorCodes.Success, ParishMessages.SacramentApplicationRejected)
                        : MapRefusal((SacramentApplicationSaveStatus)saved.Result, ErrorMessages.SaveFailed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DecideSacramentApplicationFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of the application procedure to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="fallback">The message of an unexpected outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(SacramentApplicationSaveStatus status, string fallback)
        {
            return status switch
            {
                SacramentApplicationSaveStatus.EucharistNeeded => (ErrorCodes.UnprocessableEntity, ParishMessages.SacramentApplicationEucharistNeeded),
                SacramentApplicationSaveStatus.BaptismNeeded => (ErrorCodes.UnprocessableEntity, ParishMessages.SacramentApplicationBaptismNeeded),
                SacramentApplicationSaveStatus.NotHead => (ErrorCodes.Forbidden, ParishMessages.SacramentApplicationNotHead),
                SacramentApplicationSaveStatus.NotPending => (ErrorCodes.Conflict, ParishMessages.SacramentApplicationDecided),
                SacramentApplicationSaveStatus.OpenExists => (ErrorCodes.Conflict, ParishMessages.SacramentApplicationOpen),
                SacramentApplicationSaveStatus.Received => (ErrorCodes.Conflict, ParishMessages.SacramentApplicationReceived),
                SacramentApplicationSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                SacramentApplicationSaveStatus.Done => (ErrorCodes.InternalServerError, fallback),
                _ => (ErrorCodes.InternalServerError, fallback)
            };
        }

        #endregion Helpers
    }
}
