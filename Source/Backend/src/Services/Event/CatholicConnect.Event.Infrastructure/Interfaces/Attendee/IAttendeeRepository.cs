namespace CatholicConnect.Event.Infrastructure.Interfaces.Attendee
{
    /// <summary>
    /// Repository interface for the attendees of an event in the Event microservice (list, detail, staff add, edit, delete, import, check-in and the import template).
    /// Repository Responsibility:
    /// - Declares the stored procedure calls of Event.usp_Attendee_Manage used by AttendeeService and CheckInService; the parish and the user come from UserContextData,
    ///   never from the request.
    /// </summary>
    public interface IAttendeeRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the attendees of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Attendees and Check-In lists.
        /// Request Flow: IAttendeeService.GetAttendeeListAsync() -> IAttendeeRepository.GetAttendeeListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: An event of another parish has no header row: the method answers null.
        /// Repository Interaction: Runs ActionId DefaultNumber.One (list) of Event.usp_Attendee_Manage (header, page, total count).
        /// Response Details: The page with the event header, or null.
        /// </remarks>
        /// <param name="query">The event, paging, search, sort and filter values.</param>
        /// <returns>The page, or null when the event is not of the parish.</returns>
        Task<AttendeePage?> GetAttendeeListAsync(AttendeeQueryDTO query);

        /// <summary>
        /// Reads one attendee of an event with its answers, the questions of the event and its live tickets (the blank add form for id 0).
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the add and edit forms.
        /// Request Flow: IAttendeeService.GetAttendeeByIdAsync() -> IAttendeeRepository.GetAttendeeByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: No header row (an event of another parish) answers null; an id that is not an attendee of the event leaves Attendee null.
        /// Repository Interaction: Runs ActionId DefaultNumber.Two (by id) of Event.usp_Attendee_Manage (five result sets).
        /// Response Details: The detail, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier, or 0 for the blank form.</param>
        /// <returns>The detail, or null when the event is not of the parish.</returns>
        Task<AttendeeDetailResult?> GetAttendeeByIdAsync(int eventId, int id);

        /// <summary>
        /// Reads what the import template and the import validation need: the event header, the live tickets and the questions.
        /// </summary>
        /// <remarks>
        /// Purpose: Build the import template and validate an import file.
        /// Request Flow: IAttendeeService.GetImportTemplateAsync() and ImportAttendeesAsync() -> IAttendeeRepository.GetImportTemplateAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: No header row (an event of another parish) answers null.
        /// Repository Interaction: Runs ActionId DefaultNumber.Nine (import template) of Event.usp_Attendee_Manage (three result sets).
        /// Response Details: The header, tickets and questions, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The template data, or null when the event is not of the parish.</returns>
        Task<AttendeeImportTemplateResult?> GetImportTemplateAsync(int eventId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an attendee to an event through a staff booking.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IAttendeeService.AddAttendeeAsync() -> IAttendeeRepository.AddAttendeeAsync() -> SQL Server.
        /// Validation Details: None; the answers are serialised as a JSON array of the question and the text.
        /// Business Logic: The procedure applies the sale rules of phase 5 except the sales period (decision P6-4).
        /// Repository Interaction: Runs ActionId DefaultNumber.Three (add) of Event.usp_Attendee_Manage.
        /// Response Details: The new attendee id, or an AttendeeSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The attendee.</param>
        /// <returns>The outcome row.</returns>
        Task<TicketingSaveResult> AddAttendeeAsync(int eventId, AttendeeDTO input);

        /// <summary>
        /// Imports attendees from the validated rows of an Excel file, all or none.
        /// </summary>
        /// <remarks>
        /// Purpose: The Import step of the Import Attendees page.
        /// Request Flow: IAttendeeService.ImportAttendeesAsync() -> IAttendeeRepository.ImportAttendeesAsync() -> SQL Server.
        /// Validation Details: None; the service validated the rows.
        /// Business Logic: One set-based insert of staff bookings, attendees and answers in one transaction.
        /// Repository Interaction: Runs ActionId DefaultNumber.Six (import) of Event.usp_Attendee_Manage (outcome row, then the error rows after -22).
        /// Response Details: The outcome with the error rows.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="rowsJson">The rows as a JSON array.</param>
        /// <returns>The outcome.</returns>
        Task<AttendeeImportOutcomeResult> ImportAttendeesAsync(int eventId, string rowsJson);

        /// <summary>
        /// Checks an attendee in by the attendee code of this event.
        /// </summary>
        /// <remarks>
        /// Purpose: The scan box of the Check-In page.
        /// Request Flow: ICheckInService.CheckInAsync() -> IAttendeeRepository.CheckInByCodeAsync() -> SQL Server.
        /// Validation Details: None; the code was validated before the action ran.
        /// Business Logic: A code of another event is not found; the check-in is one indexed update that only succeeds once.
        /// Repository Interaction: Runs ActionId DefaultNumber.Seven (check in) of Event.usp_Attendee_Manage with the code.
        /// Response Details: The outcome row with the attendee.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="code">The attendee code.</param>
        /// <returns>The outcome row.</returns>
        Task<CheckInOutcomeResult> CheckInByCodeAsync(int eventId, string code);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the names, the e-mail and the answers of an attendee.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IAttendeeService.UpdateAttendeeAsync() -> IAttendeeRepository.UpdateAttendeeAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The ticket never changes; the answers are replaced.
        /// Repository Interaction: Runs ActionId DefaultNumber.Four (update) of Event.usp_Attendee_Manage.
        /// Response Details: 1 or an AttendeeSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <param name="input">The attendee.</param>
        /// <returns>The outcome row.</returns>
        Task<TicketingSaveResult> UpdateAttendeeAsync(int eventId, int id, AttendeeBaseDTO input);

        /// <summary>
        /// Checks an attendee in by the identifier.
        /// </summary>
        /// <remarks>
        /// Purpose: The Check In row action.
        /// Request Flow: ICheckInService.CheckInAttendeeAsync() -> IAttendeeRepository.CheckInByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: As the check-in by code.
        /// Repository Interaction: Runs ActionId DefaultNumber.Seven (check in) of Event.usp_Attendee_Manage with the identifier.
        /// Response Details: The outcome row with the attendee.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<CheckInOutcomeResult> CheckInByIdAsync(int eventId, int id);

        /// <summary>
        /// Undoes the check-in of an attendee.
        /// </summary>
        /// <remarks>
        /// Purpose: The Undo Check-In row action.
        /// Request Flow: ICheckInService.UndoCheckInAsync() -> IAttendeeRepository.UndoCheckInAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only a checked-in attendee can be undone.
        /// Repository Interaction: Runs ActionId DefaultNumber.Eight (undo check-in) of Event.usp_Attendee_Manage.
        /// Response Details: The outcome row with the attendee.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<CheckInOutcomeResult> UndoCheckInAsync(int eventId, int id);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a staff-added or imported attendee that is not checked in.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of an attendee row.
        /// Request Flow: IAttendeeService.DeleteAttendeeAsync() -> IAttendeeRepository.DeleteAttendeeAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The empty staff booking goes with the last attendee (decision P6-5).
        /// Repository Interaction: Runs ActionId DefaultNumber.Five (delete) of Event.usp_Attendee_Manage.
        /// Response Details: 1 or an AttendeeSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<TicketingSaveResult> DeleteAttendeeAsync(int eventId, int id);

        #endregion DELETE Methods
    }
}
