namespace CatholicConnect.Institution.Application.Services.StaffExit
{
    /// <summary>
    /// Business-logic implementation of IStaffExitService for the Institution microservice (Exit tab of Staff Details, Institutions phase IN5).
    /// Service Responsibility:
    /// - Reads and records the exit of the person of a staff row of the token's institution (recording ends every current staff row of the person and switches the login
    ///   off, in one transaction of the procedure), maps the procedure outcomes to catalog messages and owns every ResultArgs.
    /// </summary>
    public class StaffExitService(IStaffExitRepository repository, UserContextData userContext, ILogger<StaffExitService> logger): IStaffExitService
    {
        #region GET Methods

        /// <summary>
        /// Returns the newest exit of the person of a staff row and the person's current state here.
        /// </summary>
        /// <remarks>
        /// Purpose: The Exit tab of Staff Details.
        /// Request Flow: StaffExitController.GetStaffExit() -> StaffExitService.GetAsync() -> IStaffExitRepository.GetAsync().
        /// Validation Details: FeatureAccessFilter checked the Staff right; the token must carry an account and an institution.
        /// Business Logic: Read only; a staff row of another institution answers NotFound; a person without an exit gets a row with a null Id.
        /// Repository Interaction: Calls IStaffExitRepository.GetAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the exit; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="staffId">Any live staff row of the person.</param>
        /// <returns>ResultArgs containing a StaffExitResult.</returns>
        public async Task<ResultArgs> GetAsync(int staffId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var exit = await repository.GetAsync(staffId);
                    result.StatusCode = exit is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = exit is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = exit;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffTrackingLogMessages.GetRecordsFailed, staffId, userContext.InstitutionId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the active exit reasons.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reason list of the Exit tab.
        /// Request Flow: StaffExitController.GetExitReasons() -> StaffExitService.GetReasonsAsync() -> IStaffExitRepository.GetReasonsAsync().
        /// Validation Details: FeatureAccessFilter checked the Staff right; the token must carry an account and an institution.
        /// Business Logic: A fixed list, the same for every institution.
        /// Repository Interaction: Calls IStaffExitRepository.GetReasonsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the reasons; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing a list of StaffTrackingOptionResult.</returns>
        public async Task<ResultArgs> GetReasonsAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetReasonsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffTrackingLogMessages.GetRecordsFailed, 0, userContext.InstitutionId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records an exit: ends every current staff row of the person and switches the login off.
        /// </summary>
        /// <remarks>
        /// Purpose: The Record Exit button of the Exit tab.
        /// Request Flow: StaffExitController.SaveStaffExit() -> StaffExitService.AddAsync() -> IStaffExitRepository.AddAsync().
        /// Validation Details: StaffExitDTOValidator ran before the action; FeatureAccessFilter checked Read/Write on Staff; the token must carry an account and an institution.
        /// Business Logic: The rules of the Staff page for a row with a login (666): only the Admin ends a row marked Admin or with a login (-1), a congregation row is ended by
        /// the congregation (-2), one active Admin must remain (-11); the date is not before a current Date From (-7); a person without a current row has left already (-9).
        /// Repository Interaction: Calls IStaffExitRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new identifier; UnAuthorized; NotFound; Forbidden (Admin only); Conflict (congregation row, already
        /// left, last Admin); BadRequest (reason, date); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The staff row, the date and the fields.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddAsync(StaffExitDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    int saved = await repository.AddAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (StaffExitOutcome)saved switch
                    {
                        StaffExitOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        StaffExitOutcome.AdminOnly => (ErrorCodes.Forbidden, StaffMessages.AdminOnly),
                        StaffExitOutcome.CongregationRow => (ErrorCodes.Conflict, StaffMessages.CongregationRow),
                        StaffExitOutcome.ReasonInvalid => (ErrorCodes.BadRequest, StaffTrackingMessages.ExitReasonInvalid),
                        StaffExitOutcome.DateInvalid => (ErrorCodes.BadRequest, StaffTrackingMessages.ExitOnInvalid),
                        StaffExitOutcome.AlreadyLeft => (ErrorCodes.Conflict, StaffTrackingMessages.AlreadyLeft),
                        StaffExitOutcome.LastAdmin => (ErrorCodes.Conflict, StaffMessages.LastAdmin),
                        StaffExitOutcome.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffTrackingLogMessages.SaveRecordFailed, input.StaffId, userContext.InstitutionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the reason, the rehire flag and the note of an exit.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of a recorded exit.
        /// Request Flow: StaffExitController.UpdateStaffExit() -> StaffExitService.UpdateAsync() -> IStaffExitRepository.UpdateAsync().
        /// Validation Details: StaffExitUpdateDTOValidator ran before the action; FeatureAccessFilter checked Read/Write on Staff; the token must carry an account and an institution.
        /// Business Logic: The date is kept; an exit of another institution answers NotFound; the reason must be active (or the one already saved); the exit of a person whose ended row was marked Admin or had a login is changed by the Admin only (the rule of the insert).
        /// Repository Interaction: Calls IStaffExitRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; BadRequest (reason); Forbidden (not the Admin); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The exit and the fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(StaffExitUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    (result.StatusCode, result.StatusMessage) = (StaffExitOutcome)await repository.UpdateAsync(input) switch
                    {
                        StaffExitOutcome.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        StaffExitOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        StaffExitOutcome.ReasonInvalid => (ErrorCodes.BadRequest, StaffTrackingMessages.ExitReasonInvalid),
                        StaffExitOutcome.AdminOnly => (ErrorCodes.Forbidden, StaffMessages.AdminOnly),
                        StaffExitOutcome.CongregationRow or StaffExitOutcome.DateInvalid or StaffExitOutcome.AlreadyLeft or StaffExitOutcome.LastAdmin => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffTrackingLogMessages.SaveRecordFailed, input.Id, userContext.InstitutionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
