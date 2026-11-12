namespace CatholicConnect.Parish.Application.Services.MemberNote
{
    /// <summary>
    /// Business-logic implementation of IMemberNoteService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Notes card of the member form, maps the typed procedure outcomes to catalog messages and explicit status codes,
    ///   and logs failures; the parish is the signed-in user's.
    /// </summary>
    public class MemberNoteService(IMemberNoteRepository repository, UserContextData userContext, ILogger<MemberNoteService> logger): IMemberNoteService
    {
        #region GET Methods

        /// <summary>
        /// Returns the notes of a member of the parish, latest first.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Notes card.
        /// Request Flow: MemberNoteController.GetNotes() -> MemberNoteService.GetNotesAsync() -> IMemberNoteRepository.GetNotesAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A member of another parish has no rows; a bounded list returned whole.
        /// Repository Interaction: Calls IMemberNoteRepository.GetNotesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the notes; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="memberId">The member identifier.</param>
        /// <returns>ResultArgs containing the notes.</returns>
        public async Task<ResultArgs> GetNotesAsync(int memberId)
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
                    result.ResultData = await repository.GetNotesAsync(memberId);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetNotesFailed, memberId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one note of a member of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit dialog.
        /// Request Flow: MemberNoteController.GetNote() -> MemberNoteService.GetNoteByIdAsync() -> IMemberNoteRepository.GetNoteByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A note of another parish answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IMemberNoteRepository.GetNoteByIdAsync().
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetNoteFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a note on a member of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add dialog.
        /// Request Flow: MemberNoteController.SaveNote() -> MemberNoteService.AddNoteAsync() -> IMemberNoteRepository.AddNoteAsync().
        /// Validation Details: MemberNoteDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (Created with the new id, Conflict for the same note on the same date, UnprocessableEntity for a member of another parish).
        /// Repository Interaction: Calls IMemberNoteRepository.AddNoteAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddNoteAsync(MemberNoteDTO input)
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
                        (result.StatusCode, result.StatusMessage) = (MemberNoteStatus)saved.Result switch
                        {
                            MemberNoteStatus.Duplicate => (ErrorCodes.Conflict, ParishMessages.NoteDuplicate),
                            MemberNoteStatus.MemberInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.MemberInvalid),
                            MemberNoteStatus.NotFound or MemberNoteStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                            _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveNoteFailed, input.MemberId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a note of a member of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit dialog.
        /// Request Flow: MemberNoteController.UpdateNote() -> MemberNoteService.UpdateNoteAsync() -> IMemberNoteRepository.UpdateNoteAsync().
        /// Validation Details: MemberNoteUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (Success, NotFound, Conflict for the same note on the same date); the member never changes.
        /// Repository Interaction: Calls IMemberNoteRepository.UpdateNoteAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateNoteAsync(MemberNoteUpdateDTO input)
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
                    (result.StatusCode, result.StatusMessage) = (MemberNoteStatus)saved.Result switch
                    {
                        MemberNoteStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        MemberNoteStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        MemberNoteStatus.Duplicate => (ErrorCodes.Conflict, ParishMessages.NoteDuplicate),
                        MemberNoteStatus.MemberInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UpdateNoteFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a note of a member of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Notes card.
        /// Request Flow: MemberNoteController.DeleteNote() -> MemberNoteService.DeleteNoteAsync() -> IMemberNoteRepository.DeleteNoteAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome (Success, NotFound).
        /// Repository Interaction: Calls IMemberNoteRepository.DeleteNoteAsync().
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
                    (result.StatusCode, result.StatusMessage) = (MemberNoteStatus)deleted.Result switch
                    {
                        MemberNoteStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        MemberNoteStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        MemberNoteStatus.Duplicate or MemberNoteStatus.MemberInvalid => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteNoteFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
