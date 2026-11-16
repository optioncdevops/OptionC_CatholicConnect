namespace CatholicConnect.Parish.Application.Services.StaffNote
{
    /// <summary>
    /// Business-logic implementation of IStaffNoteService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Notes card of the staff form, maps the typed procedure outcomes to catalog messages and explicit status codes,
    ///   and logs failures; the parish is the signed-in user's.
    /// </summary>
    public class StaffNoteService(IStaffNoteRepository repository, UserContextData userContext, ILogger<StaffNoteService> logger): IStaffNoteService
    {
        #region GET Methods

        /// <summary>
        /// Returns the notes of a staff member of the parish, latest first.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Notes card.
        /// Request Flow: StaffNoteController.GetNotes() -> StaffNoteService.GetNotesAsync() -> IStaffNoteRepository.GetNotesAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A staff member of another parish has no rows; a bounded list returned whole.
        /// Repository Interaction: Calls IStaffNoteRepository.GetNotesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the notes; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="staffId">The staff member identifier.</param>
        /// <returns>ResultArgs containing the notes.</returns>
        public async Task<ResultArgs> GetNotesAsync(int staffId)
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
                    result.ResultData = await repository.GetNotesAsync(staffId);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStaffNotesFailed, staffId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one note of a staff member of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit dialog.
        /// Request Flow: StaffNoteController.GetNote() -> StaffNoteService.GetNoteByIdAsync() -> IStaffNoteRepository.GetNoteByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A note of another parish answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IStaffNoteRepository.GetNoteByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The note identifier.</param>
        /// <returns>ResultArgs containing the note.</returns>
        public async Task<ResultArgs> GetNoteByIdAsync(int id)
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
                    var note = await repository.GetNoteByIdAsync(id);
                    result.StatusCode = note is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = note is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = note;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStaffNoteFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a note on a staff member of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add dialog.
        /// Request Flow: StaffNoteController.SaveNote() -> StaffNoteService.AddNoteAsync() -> IStaffNoteRepository.AddNoteAsync().
        /// Validation Details: StaffNoteDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (Created with the new id, Conflict for the same note on the same date, UnprocessableEntity for a staff member of another parish).
        /// Repository Interaction: Calls IStaffNoteRepository.AddNoteAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddNoteAsync(StaffNoteDTO input)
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
                    var saved = await repository.AddNoteAsync(input);
                    if (saved.Result > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        result.ResultData = saved.Result;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = (StaffNoteStatus)saved.Result switch
                        {
                            StaffNoteStatus.Duplicate => (ErrorCodes.Conflict, ParishMessages.NoteDuplicate),
                            StaffNoteStatus.StaffInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.StaffInvalid),
                            StaffNoteStatus.NotFound or StaffNoteStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                            _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStaffNoteFailed, input.StaffId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a note of a staff member of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit dialog.
        /// Request Flow: StaffNoteController.UpdateNote() -> StaffNoteService.UpdateNoteAsync() -> IStaffNoteRepository.UpdateNoteAsync().
        /// Validation Details: StaffNoteUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (Success, NotFound, Conflict for the same note on the same date); the staff member never changes.
        /// Repository Interaction: Calls IStaffNoteRepository.UpdateNoteAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateNoteAsync(StaffNoteUpdateDTO input)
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
                    var saved = await repository.UpdateNoteAsync(input);
                    (result.StatusCode, result.StatusMessage) = (StaffNoteStatus)saved.Result switch
                    {
                        StaffNoteStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        StaffNoteStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        StaffNoteStatus.Duplicate => (ErrorCodes.Conflict, ParishMessages.NoteDuplicate),
                        StaffNoteStatus.StaffInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UpdateStaffNoteFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a note of a staff member of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Notes card.
        /// Request Flow: StaffNoteController.DeleteNote() -> StaffNoteService.DeleteNoteAsync() -> IStaffNoteRepository.DeleteNoteAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome (Success, NotFound).
        /// Repository Interaction: Calls IStaffNoteRepository.DeleteNoteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The note identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteNoteAsync(int id)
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
                    var deleted = await repository.DeleteNoteAsync(id);
                    (result.StatusCode, result.StatusMessage) = (StaffNoteStatus)deleted.Result switch
                    {
                        StaffNoteStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        StaffNoteStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        StaffNoteStatus.Duplicate or StaffNoteStatus.StaffInvalid => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteStaffNoteFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
