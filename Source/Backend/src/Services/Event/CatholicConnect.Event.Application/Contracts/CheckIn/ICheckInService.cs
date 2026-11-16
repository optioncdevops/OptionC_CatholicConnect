namespace CatholicConnect.Event.Application.Contracts.CheckIn
{
    /// <summary>
    /// Service contract for the check-in of the attendees of an event in the Event microservice: the check-in list, the check-in by code, by row, and the undo.
    /// Service Responsibility:
    /// - Applies the rules of decision P6-6 and returns ResultArgs; the staff user is the signed-in user's (stamped by the procedure), never a value of the request.
    /// </summary>
    public interface ICheckInService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the attendees of an event for the check-in page.
        /// </summary>
        /// <remarks>
        /// Purpose: The Check-In page list with the check-in status filter.
        /// Request Flow: CheckInController.GetCheckIns() -> ICheckInService.GetCheckInListAsync() -> IAttendeeRepository.GetAttendeeListAsync().
        /// Validation Details: AttendeeQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The same list as the Attendees page; an event of another parish answers NotFound.
        /// Repository Interaction: Calls IAttendeeRepository.GetAttendeeListAsync().
        /// Response Details: Success with the page; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The event, paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetCheckInListAsync(AttendeeQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Checks an attendee in by the attendee code typed or scanned into the scan box.
        /// </summary>
        /// <remarks>
        /// Purpose: The scan box.
        /// Request Flow: CheckInController.CheckIn() -> ICheckInService.CheckInAsync() -> IAttendeeRepository.CheckInByCodeAsync().
        /// Validation Details: CheckInDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Success with the attendee; NotFound for a code of another event; Conflict for an attendee already checked in (with the attendee) or a Completed event.
        /// Repository Interaction: Calls IAttendeeRepository.CheckInByCodeAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The attendee code.</param>
        /// <returns>ResultArgs with the outcome and the attendee.</returns>
        Task<ResultArgs> CheckInAsync(int eventId, CheckInDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Checks an attendee in by the row action.
        /// </summary>
        /// <remarks>
        /// Purpose: The Check In row action.
        /// Request Flow: CheckInController.CheckInAttendee() -> ICheckInService.CheckInAttendeeAsync() -> IAttendeeRepository.CheckInByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: As the check-in by code.
        /// Repository Interaction: Calls IAttendeeRepository.CheckInByIdAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <returns>ResultArgs with the outcome and the attendee.</returns>
        Task<ResultArgs> CheckInAttendeeAsync(int eventId, int id);

        /// <summary>
        /// Undoes the check-in of an attendee.
        /// </summary>
        /// <remarks>
        /// Purpose: The Undo Check-In row action.
        /// Request Flow: CheckInController.UndoCheckIn() -> ICheckInService.UndoCheckInAsync() -> IAttendeeRepository.UndoCheckInAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Success with the attendee; NotFound; Conflict for an attendee who is not checked in or a Completed event.
        /// Repository Interaction: Calls IAttendeeRepository.UndoCheckInAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <returns>ResultArgs with the outcome and the attendee.</returns>
        Task<ResultArgs> UndoCheckInAsync(int eventId, int id);

        #endregion PUT Methods
    }
}
