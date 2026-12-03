namespace CatholicConnect.Event.Application.Contracts.Attendee
{
    /// <summary>
    /// Service contract for the attendees of an event in the Event microservice: list, detail, staff add, edit, delete, import and the import template.
    /// Service Responsibility:
    /// - Applies the business rules of phase 6 (decisions P6-2 to P6-7) and returns ResultArgs; the parish and the user are the signed-in user's, never a value of the request.
    /// </summary>
    public interface IAttendeeService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the attendees of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: The Attendees page.
        /// Request Flow: AttendeeController.GetAttendees() -> IAttendeeService.GetAttendeeListAsync() -> IAttendeeRepository.GetAttendeeListAsync().
        /// Validation Details: AttendeeQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An event of another parish answers NotFound.
        /// Repository Interaction: Calls IAttendeeRepository.GetAttendeeListAsync().
        /// Response Details: Success with the page; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The event, paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetAttendeeListAsync(AttendeeQueryDTO query);

        /// <summary>
        /// Returns one attendee with its answers, the questions and the live tickets of the event (the blank add form for id 0).
        /// </summary>
        /// <remarks>
        /// Purpose: The add and edit forms.
        /// Request Flow: AttendeeController.GetAttendeeById() -> IAttendeeService.GetAttendeeByIdAsync() -> IAttendeeRepository.GetAttendeeByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish, or an id above 0 that is not an attendee of the event, answers NotFound.
        /// Repository Interaction: Calls IAttendeeRepository.GetAttendeeByIdAsync().
        /// Response Details: Success with the detail; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier, or 0 for the blank form.</param>
        /// <returns>ResultArgs containing the detail.</returns>
        Task<ResultArgs> GetAttendeeByIdAsync(int eventId, int id);

        /// <summary>
        /// Returns the attendee import template of an event as an Excel file.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template step of the import.
        /// Request Flow: AttendeeController.GetImportTemplate() -> IAttendeeService.GetImportTemplateAsync() -> IAttendeeRepository.GetImportTemplateAsync() and IAttendeeImportService.BuildTemplate().
        /// Validation Details: The request must carry a user.
        /// Business Logic: One column per question of the event's form; a Completed event still gives the file.
        /// Repository Interaction: Calls IAttendeeRepository.GetImportTemplateAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetImportTemplateAsync(int eventId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an attendee to an event through a staff booking.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: AttendeeController.SaveAttendee() -> IAttendeeService.AddAttendeeAsync() -> IAttendeeRepository.AddAttendeeAsync().
        /// Validation Details: AttendeeDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id; NotFound; Conflict for a Completed event; UnprocessableEntity for a ticket that is not live, sold out, or an answer that is missing or not valid.
        /// Repository Interaction: Calls IAttendeeRepository.AddAttendeeAsync().
        /// Response Details: Created; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The attendee.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddAttendeeAsync(int eventId, AttendeeDTO input);

        /// <summary>
        /// Imports the attendees of an Excel file, all or none.
        /// </summary>
        /// <remarks>
        /// Purpose: The Import step of the import.
        /// Request Flow: AttendeeController.ImportAttendees() -> IAttendeeService.ImportAttendeesAsync() -> IAttendeeRepository, IAttendeeImportService.ParseImport(), IAttendeeRepository.ImportAttendeesAsync().
        /// Validation Details: AttendeeImportDTOValidator ran before the action (type, signature, size); the service validates the content of the file row by row.
        /// Business Logic: NotFound; Conflict for a Completed event; UnprocessableEntity with the row list when any row is wrong (nothing is written), or for a file that is not a workbook, empty, too long or not the template; Created with the counts.
        /// Repository Interaction: Calls IAttendeeRepository.GetImportTemplateAsync() and ImportAttendeesAsync().
        /// Response Details: Created; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ImportAttendeesAsync(int eventId, AttendeeImportDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the names, the e-mail and the answers of an attendee.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: AttendeeController.UpdateAttendee() -> IAttendeeService.UpdateAttendeeAsync() -> IAttendeeRepository.UpdateAttendeeAsync().
        /// Validation Details: AttendeeBaseDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Success with "Updated successfully."; NotFound; Conflict for a Completed event; UnprocessableEntity for an answer that is missing or not valid.
        /// Repository Interaction: Calls IAttendeeRepository.UpdateAttendeeAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <param name="input">The attendee.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAttendeeAsync(int eventId, int id, AttendeeBaseDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a staff-added or imported attendee that is not checked in.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of an attendee row.
        /// Request Flow: AttendeeController.DeleteAttendee() -> IAttendeeService.DeleteAttendeeAsync() -> IAttendeeRepository.DeleteAttendeeAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Success with "Deleted successfully."; NotFound; Conflict for a Completed event, an attendee of a participant booking or a checked-in attendee.
        /// Repository Interaction: Calls IAttendeeRepository.DeleteAttendeeAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAttendeeAsync(int eventId, int id);

        #endregion DELETE Methods
    }
}
