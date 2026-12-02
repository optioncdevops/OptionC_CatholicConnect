namespace CatholicConnect.Event.Application.Services.Attendee
{
    /// <summary>
    /// Business-logic implementation of IAttendeeService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Attendees page, maps the typed procedure outcomes (AttendeeSaveStatus) to catalog messages and explicit status codes, reads the
    ///   import workbook through IAttendeeImportService before anything is written, and builds the import template; the parish and the user are the signed-in user's (in the
    ///   repository), never a value of the request.
    /// </summary>
    public class AttendeeService(IAttendeeRepository repository, IAttendeeImportService importService, UserContextData userContext, ILogger<AttendeeService> logger): IAttendeeService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the attendees of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: The Attendees page.
        /// Request Flow: AttendeeController.GetAttendees() -> AttendeeService.GetAttendeeListAsync() -> IAttendeeRepository.GetAttendeeListAsync().
        /// Validation Details: AttendeeQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An event of another parish (no header) answers NotFound with "No record found.".
        /// Repository Interaction: Calls IAttendeeRepository.GetAttendeeListAsync().
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The event, paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetAttendeeListAsync(AttendeeQueryDTO query)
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
                    var page = await repository.GetAttendeeListAsync(query);
                    result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = page;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetAttendeesFailed, query.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one attendee with its answers, the questions and the live tickets of the event (the blank add form for id 0).
        /// </summary>
        /// <remarks>
        /// Purpose: The add and edit forms.
        /// Request Flow: AttendeeController.GetAttendeeById() -> AttendeeService.GetAttendeeByIdAsync() -> IAttendeeRepository.GetAttendeeByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish, or an id above 0 that is not an attendee of the event, answers NotFound; id 0 is the blank form.
        /// Repository Interaction: Calls IAttendeeRepository.GetAttendeeByIdAsync().
        /// Response Details: Success with "Data retrieved successfully." and the detail; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier, or 0 for the blank form.</param>
        /// <returns>ResultArgs containing the detail.</returns>
        public async Task<ResultArgs> GetAttendeeByIdAsync(int eventId, int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (eventId < 1 || id < 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    var detail = await repository.GetAttendeeByIdAsync(eventId, id);
                    bool found = detail is not null && (id == 0 || detail.Attendee is not null);
                    result.StatusCode = found ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = found ? ErrorMessages.DataRetrievedSuccessfully : ErrorMessages.NoRecordFound;
                    result.ResultData = found ? detail : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetAttendeeByIdFailed, id, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the attendee import template of an event as an Excel file.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template step of the import.
        /// Request Flow: AttendeeController.GetImportTemplate() -> AttendeeService.GetImportTemplateAsync() -> IAttendeeRepository.GetImportTemplateAsync() and IAttendeeImportService.BuildTemplate().
        /// Validation Details: The request must carry a user.
        /// Business Logic: One column per question of the event's form; a Completed event still gives the file; an event of another parish answers NotFound.
        /// Repository Interaction: Calls IAttendeeRepository.GetImportTemplateAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetImportTemplateAsync(int eventId)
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
                    var template = await repository.GetImportTemplateAsync(eventId);
                    if (template is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = new FileDownloadResult { Content = importService.BuildTemplate(template), ContentType = AttendeeLimits.XlsxContentType, FileName = AttendeeLimits.ImportTemplateFileName };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.ImportTemplateFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an attendee to an event through a staff booking.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: AttendeeController.SaveAttendee() -> AttendeeService.AddAttendeeAsync() -> IAttendeeRepository.AddAttendeeAsync().
        /// Validation Details: AttendeeDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved successfully."; NotFound; Conflict for a Completed event (-6); UnprocessableEntity for
        /// a ticket that is not live (-16), sold out (-17), a missing required answer (-18) or an answer that is not valid (-19).
        /// Repository Interaction: Calls IAttendeeRepository.AddAttendeeAsync().
        /// Response Details: Created; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The attendee.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddAttendeeAsync(int eventId, AttendeeDTO input)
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
                    var saved = await repository.AddAttendeeAsync(eventId, input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (AttendeeSaveStatus)saved.Result switch
                    {
                        AttendeeSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        AttendeeSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        AttendeeSaveStatus.TicketInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.AttendeeTicketInvalid),
                        AttendeeSaveStatus.SoldOut => (ErrorCodes.UnprocessableEntity, EventMessages.AttendeeSoldOut),
                        AttendeeSaveStatus.AnswerMissing => (ErrorCodes.UnprocessableEntity, EventMessages.AnswerMissing),
                        AttendeeSaveStatus.AnswerInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.AnswerInvalid),
                        AttendeeSaveStatus.Done or AttendeeSaveStatus.ParticipantBooking or AttendeeSaveStatus.AlreadyCheckedIn or AttendeeSaveStatus.NotCheckedIn or AttendeeSaveStatus.RowError => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SaveAttendeeFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Imports the attendees of an Excel file, all or none.
        /// </summary>
        /// <remarks>
        /// Purpose: The Import step of the import.
        /// Request Flow: AttendeeController.ImportAttendees() -> AttendeeService.ImportAttendeesAsync() -> IAttendeeRepository.GetImportTemplateAsync(), IAttendeeImportService.ParseImport(), IAttendeeRepository.ImportAttendeesAsync().
        /// Validation Details: AttendeeImportDTOValidator ran before the action (extension, signature, size); the service validates the content row by row before the procedure is called.
        /// Business Logic: NotFound for an event of another parish; Conflict for a Completed event; UnprocessableEntity with the row list (nothing written) when a row is wrong, or
        /// with a message for a file that is not a workbook, empty, over 500 rows or not the template; the procedure re-checks the capacity (-17) and the answers inside one transaction; Created with the counts.
        /// Repository Interaction: Calls IAttendeeRepository.GetImportTemplateAsync() and ImportAttendeesAsync().
        /// Response Details: Created with "Imported successfully." and the counts; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ImportAttendeesAsync(int eventId, AttendeeImportDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var template = userContext.UserId <= 0 || input.File is null ? null : await repository.GetImportTemplateAsync(eventId);
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (input.File is null)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = EventMessages.ImportFileRequired;
                }
                else if (template is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else if (template.IsCompleted)
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = EventMessages.EventCompleted;
                }
                else
                {
                    using var memory = new MemoryStream();
                    await input.File.CopyToAsync(memory);
                    memory.Position = 0;
                    var plan = importService.ParseImport(memory, template);
                    if (plan.FailureMessage is not null || plan.Errors.Count > 0 || plan.RowsJson is null)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = plan.FailureMessage ?? EventMessages.ImportRowErrors;
                        result.ResultData = plan.Errors;
                    }
                    else
                    {
                        var outcome = await repository.ImportAttendeesAsync(eventId, plan.RowsJson);
                        (result.StatusCode, result.StatusMessage) = outcome.Result > 0 ? (ErrorCodes.Created, EventMessages.AttendeeImported) : (AttendeeSaveStatus)outcome.Result switch
                        {
                            AttendeeSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                            AttendeeSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                            AttendeeSaveStatus.SoldOut => (ErrorCodes.UnprocessableEntity, EventMessages.AttendeeSoldOut),
                            AttendeeSaveStatus.RowError or AttendeeSaveStatus.TicketInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.ImportRowErrors),
                            AttendeeSaveStatus.AnswerMissing => (ErrorCodes.UnprocessableEntity, EventMessages.AnswerMissing),
                            AttendeeSaveStatus.AnswerInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.AnswerInvalid),
                            AttendeeSaveStatus.Done or AttendeeSaveStatus.ParticipantBooking or AttendeeSaveStatus.AlreadyCheckedIn or AttendeeSaveStatus.NotCheckedIn => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                            _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                        };
                        result.ResultData = outcome.Result > 0 ? new AttendeeImportResult { ImportedCount = outcome.Result, DuplicateEmailCount = outcome.DuplicateEmails } : outcome.Errors.Count > 0 ? outcome.Errors : null;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.ImportAttendeesFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the names, the e-mail and the answers of an attendee.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: AttendeeController.UpdateAttendee() -> AttendeeService.UpdateAttendeeAsync() -> IAttendeeRepository.UpdateAttendeeAsync().
        /// Validation Details: AttendeeBaseDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated successfully."; NotFound; Conflict for a Completed event (-6); UnprocessableEntity for a missing required answer (-18) or an answer that is not valid (-19).
        /// Repository Interaction: Calls IAttendeeRepository.UpdateAttendeeAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <param name="input">The attendee.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAttendeeAsync(int eventId, int id, AttendeeBaseDTO input)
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
                    var saved = await repository.UpdateAttendeeAsync(eventId, id, input);
                    (result.StatusCode, result.StatusMessage) = (AttendeeSaveStatus)saved.Result switch
                    {
                        AttendeeSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        AttendeeSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        AttendeeSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        AttendeeSaveStatus.AnswerMissing => (ErrorCodes.UnprocessableEntity, EventMessages.AnswerMissing),
                        AttendeeSaveStatus.AnswerInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.AnswerInvalid),
                        AttendeeSaveStatus.ParticipantBooking or AttendeeSaveStatus.AlreadyCheckedIn or AttendeeSaveStatus.TicketInvalid or AttendeeSaveStatus.SoldOut or AttendeeSaveStatus.NotCheckedIn or AttendeeSaveStatus.RowError => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateAttendeeFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a staff-added or imported attendee that is not checked in.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of an attendee row.
        /// Request Flow: AttendeeController.DeleteAttendee() -> AttendeeService.DeleteAttendeeAsync() -> IAttendeeRepository.DeleteAttendeeAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Deleted successfully."; NotFound; Conflict for a Completed event (-6), an attendee of a participant booking (-14) or a checked-in attendee (-15).
        /// Repository Interaction: Calls IAttendeeRepository.DeleteAttendeeAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAttendeeAsync(int eventId, int id)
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
                    var deleted = await repository.DeleteAttendeeAsync(eventId, id);
                    (result.StatusCode, result.StatusMessage) = (AttendeeSaveStatus)deleted.Result switch
                    {
                        AttendeeSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        AttendeeSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        AttendeeSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        AttendeeSaveStatus.ParticipantBooking => (ErrorCodes.Conflict, EventMessages.AttendeeParticipantBooking),
                        AttendeeSaveStatus.AlreadyCheckedIn => (ErrorCodes.Conflict, EventMessages.AttendeeCheckedInDelete),
                        AttendeeSaveStatus.TicketInvalid or AttendeeSaveStatus.SoldOut or AttendeeSaveStatus.AnswerMissing or AttendeeSaveStatus.AnswerInvalid or AttendeeSaveStatus.NotCheckedIn or AttendeeSaveStatus.RowError => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeleteAttendeeFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
