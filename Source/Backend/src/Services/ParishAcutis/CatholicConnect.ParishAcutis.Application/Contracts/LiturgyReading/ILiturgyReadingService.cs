namespace CatholicConnect.ParishAcutis.Application.Contracts.LiturgyReading
{
    /// <summary>
    /// Service contract for the Liturgy Calendar of the ParishAcutis microservice (the daily readings).
    /// Acts as the business-logic layer between LiturgyReadingController and ILiturgyReadingRepository.
    /// Responsibility:
    /// - Declares the grid, calendar, read, add, update and delete methods and wraps every outcome in ResultArgs with an explicit status code and message.
    /// </summary>
    public interface ILiturgyReadingService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the readings for the grid.
        /// </summary>
        /// <remarks>
        /// Purpose: The reading grid (server-side paging, search, sort and date range).
        /// Request Flow: LiturgyReadingController.GetReadings() -> ILiturgyReadingService.GetReadingListAsync() -> ILiturgyReadingRepository.GetReadingListAsync().
        /// Validation Details: LiturgyReadingQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search, sort and the date range on as given (the validator owns the limits); the first reading and the gospel arrive cut for the grid.
        /// Repository Interaction: Calls ILiturgyReadingRepository.GetReadingListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and date range values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetReadingListAsync(LiturgyReadingQueryDTO query);

        /// <summary>
        /// Returns the readings of the visible window of the calendar.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the calendar view for the visible dates.
        /// Request Flow: LiturgyReadingController.GetCalendar() -> ILiturgyReadingService.GetCalendarAsync() -> ILiturgyReadingRepository.GetCalendarAsync().
        /// Validation Details: LiturgyCalendarQueryDTOValidator ran before the action (both dates, in order, at most 62 days); the request must carry a user.
        /// Business Logic: A bounded list returned whole: the identifier, the date and the title only.
        /// Repository Interaction: Calls ILiturgyReadingRepository.GetCalendarAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the events (an empty list for a window with no reading); UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The window of dates.</param>
        /// <returns>ResultArgs containing the events.</returns>
        Task<ResultArgs> GetCalendarAsync(LiturgyCalendarQueryDTO query);

        /// <summary>
        /// Returns one reading with its nine content columns.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the reading popup and the edit form.
        /// Request Flow: LiturgyReadingController.GetReading() -> ILiturgyReadingService.GetReadingByIdAsync() -> ILiturgyReadingRepository.GetReadingByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A deleted or unknown reading answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls ILiturgyReadingRepository.GetReadingByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The reading identifier.</param>
        /// <returns>ResultArgs containing the reading.</returns>
        Task<ResultArgs> GetReadingByIdAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a reading.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: LiturgyReadingController.SaveReading() -> ILiturgyReadingService.AddReadingAsync() -> ILiturgyReadingRepository.AddReadingAsync().
        /// Validation Details: LiturgyReadingDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved Successfully.", Conflict when a reading already exists for the date.
        /// Repository Interaction: Calls ILiturgyReadingRepository.AddReadingAsync().
        /// Response Details: Created; UnAuthorized; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The values of the new reading.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddReadingAsync(LiturgyReadingDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a reading.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: LiturgyReadingController.UpdateReading() -> ILiturgyReadingService.UpdateReadingAsync() -> ILiturgyReadingRepository.UpdateReadingAsync().
        /// Validation Details: LiturgyReadingUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound, Conflict when another reading already has the date.
        /// Repository Interaction: Calls ILiturgyReadingRepository.UpdateReadingAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateReadingAsync(LiturgyReadingUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a reading.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid and the popup.
        /// Request Flow: LiturgyReadingController.DeleteReading() -> ILiturgyReadingService.DeleteReadingAsync() -> ILiturgyReadingRepository.DeleteReadingAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Answers the truth: Success with "Deleted Successfully." when deleted, NotFound when there is no such reading or it is already deleted.
        /// Repository Interaction: Calls ILiturgyReadingRepository.DeleteReadingAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The reading identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteReadingAsync(int id);

        #endregion DELETE Methods
    }
}
