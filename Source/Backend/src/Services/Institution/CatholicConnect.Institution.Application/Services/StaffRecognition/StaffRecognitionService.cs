namespace CatholicConnect.Institution.Application.Services.StaffRecognition
{
    /// <summary>
    /// Business-logic implementation of IStaffRecognitionService for the Institution microservice (Role History, Years Of Service and Recognition, Institutions phase IN5).
    /// Service Responsibility:
    /// - Reads the service record (role history and years of service, computed in SQL from the staff rows) and the awards of the person of a staff row of the token's
    ///   institution, writes the awards, maps the procedure outcomes to catalog messages and owns every ResultArgs.
    /// </summary>
    public class StaffRecognitionService(IStaffRecognitionRepository repository, UserContextData userContext, ILogger<StaffRecognitionService> logger): IStaffRecognitionService
    {
        #region GET Methods

        /// <summary>
        /// Returns the role history, the years of service and the milestone suggestions of the person of a staff row.
        /// </summary>
        /// <remarks>
        /// Purpose: The Role History tab and the milestone suggestions of the Recognition tab.
        /// Request Flow: StaffRecognitionController.GetServiceRecord() -> StaffRecognitionService.GetServiceRecordAsync() -> IStaffRecognitionRepository.GetServiceRecordAsync().
        /// Validation Details: FeatureAccessFilter checked the Staff right; the token must carry an account and an institution.
        /// Business Logic: Read only (the role history is the staff rows, a congregation row marked); a staff row of another institution answers NotFound.
        /// Repository Interaction: Calls IStaffRecognitionRepository.GetServiceRecordAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the service record; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="staffId">Any live staff row of the person.</param>
        /// <returns>ResultArgs containing a StaffServiceRecordResult.</returns>
        public async Task<ResultArgs> GetServiceRecordAsync(int staffId)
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
                    var record = await repository.GetServiceRecordAsync(staffId);
                    result.StatusCode = record is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = record is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = record;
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
        /// Returns one page of a person's recognitions.
        /// </summary>
        /// <remarks>
        /// Purpose: The list of the Recognition tab.
        /// Request Flow: StaffRecognitionController.GetStaffRecognitions() -> StaffRecognitionService.GetListAsync() -> IStaffRecognitionRepository.GetListAsync().
        /// Validation Details: StaffRecognitionQueryDTOValidator ran before the action; FeatureAccessFilter checked the Staff right; the token must carry an account and an institution.
        /// Business Logic: The query is passed on as given; a staff row of another institution gives an empty page.
        /// Repository Interaction: Calls IStaffRecognitionRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The person's staff row, paging, search and sort.</param>
        /// <returns>ResultArgs containing a PagedResult of StaffRecognitionResult.</returns>
        public async Task<ResultArgs> GetListAsync(StaffRecognitionQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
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
                    result.ResultData = await repository.GetListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffTrackingLogMessages.GetRecordsFailed, query.StaffId, userContext.InstitutionId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one recognition with its note.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit dialog of a recognition.
        /// Request Flow: StaffRecognitionController.GetStaffRecognitionById() -> StaffRecognitionService.GetByIdAsync() -> IStaffRecognitionRepository.GetByIdAsync().
        /// Validation Details: FeatureAccessFilter checked the Staff right; the token must carry an account and an institution.
        /// Business Logic: An award of another institution answers NotFound.
        /// Repository Interaction: Calls IStaffRecognitionRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the award; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The award identifier.</param>
        /// <returns>ResultArgs containing a StaffRecognitionDetailResult.</returns>
        public async Task<ResultArgs> GetByIdAsync(int id)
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
                    var award = await repository.GetByIdAsync(id);
                    result.StatusCode = award is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = award is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = award;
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
        /// Adds a recognition, or confirms a suggested milestone.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of a new recognition and the Confirm of a milestone suggestion.
        /// Request Flow: StaffRecognitionController.SaveStaffRecognition() -> StaffRecognitionService.AddAsync() -> IStaffRecognitionRepository.AddAsync().
        /// Validation Details: StaffRecognitionDTOValidator ran before the action; FeatureAccessFilter checked Read/Write on Staff; the token must carry an account and an institution.
        /// Business Logic: One live award per person and milestone (-3).
        /// Repository Interaction: Calls IStaffRecognitionRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new identifier; UnAuthorized; NotFound; Conflict (milestone awarded); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The staff row and the fields.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddAsync(StaffRecognitionDTO input)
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
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (StaffTrackingOutcome)saved switch
                    {
                        StaffTrackingOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        StaffTrackingOutcome.MilestoneAwarded => (ErrorCodes.Conflict, StaffTrackingMessages.MilestoneAwarded),
                        StaffTrackingOutcome.Done or StaffTrackingOutcome.AlreadyRecorded or StaffTrackingOutcome.CredentialTypeInvalid or StaffTrackingOutcome.DatesInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffTrackingLogMessages.SaveRecordFailed, 0, userContext.InstitutionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a recognition.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of an existing recognition.
        /// Request Flow: StaffRecognitionController.UpdateStaffRecognition() -> StaffRecognitionService.UpdateAsync() -> IStaffRecognitionRepository.UpdateAsync().
        /// Validation Details: StaffRecognitionUpdateDTOValidator ran before the action; FeatureAccessFilter checked Read/Write on Staff; the token must carry an account and an
        /// institution.
        /// Business Logic: One live award per person and milestone (-3); an award of another institution answers NotFound.
        /// Repository Interaction: Calls IStaffRecognitionRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The award and the fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(StaffRecognitionUpdateDTO input)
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
                    (result.StatusCode, result.StatusMessage) = (StaffTrackingOutcome)await repository.UpdateAsync(input) switch
                    {
                        StaffTrackingOutcome.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        StaffTrackingOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        StaffTrackingOutcome.MilestoneAwarded => (ErrorCodes.Conflict, StaffTrackingMessages.MilestoneAwarded),
                        StaffTrackingOutcome.AlreadyRecorded or StaffTrackingOutcome.CredentialTypeInvalid or StaffTrackingOutcome.DatesInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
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

        #region DELETE Methods

        /// <summary>
        /// Deletes a recognition.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Recognition tab.
        /// Request Flow: StaffRecognitionController.DeleteStaffRecognition() -> StaffRecognitionService.DeleteAsync() -> IStaffRecognitionRepository.DeleteAsync().
        /// Validation Details: FeatureAccessFilter checked Read/Write on Staff; the token must carry an account and an institution.
        /// Business Logic: Soft delete; an award of another institution answers NotFound.
        /// Repository Interaction: Calls IStaffRecognitionRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The award identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAsync(int id)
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
                    bool done = (StaffTrackingOutcome)await repository.DeleteAsync(id) == StaffTrackingOutcome.Done;
                    result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done ? ErrorMessages.DeleteSuccess : ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffTrackingLogMessages.DeleteRecordFailed, id, userContext.InstitutionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
