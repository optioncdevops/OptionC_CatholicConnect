namespace CatholicConnect.ParishAcutis.Infrastructure.Interfaces.LiturgyReading
{
    /// <summary>
    /// Repository interface for the Liturgy Calendar of the ParishAcutis microservice.
    /// Repository Responsibility:
    /// - Declares the ParishAcutis.usp_LiturgyReading_Manage calls used by LiturgyReadingService; only Result DTOs leave this layer.
    /// </summary>
    public interface ILiturgyReadingRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the readings for the grid.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the reading grid.
        /// Request Flow: ILiturgyReadingService.GetReadingListAsync() -> ILiturgyReadingRepository.GetReadingListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search, sort and the optional date range as given and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.LiturgyReadingManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of LiturgyReadingListResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and date range values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<LiturgyReadingListResult>> GetReadingListAsync(LiturgyReadingQueryDTO query);

        /// <summary>
        /// Reads the readings of a window of dates for the calendar view.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the calendar for the visible dates.
        /// Request Flow: ILiturgyReadingService.GetCalendarAsync() -> ILiturgyReadingRepository.GetCalendarAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Reads only the identifier, the date and the title of the readings from the first to the last date, both included, by date.
        /// Repository Interaction: Runs StoredProcedure.LiturgyReadingManage with ActionId DefaultNumber.Six (calendar window) through IDapperHandler.QueryAsync.
        /// Response Details: The events of the window.
        /// </remarks>
        /// <param name="query">The window of dates.</param>
        /// <returns>The events of the window.</returns>
        Task<List<LiturgyReadingCalendarResult>> GetCalendarAsync(LiturgyCalendarQueryDTO query);

        /// <summary>
        /// Reads one reading with its nine content columns.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the reading popup and the edit form.
        /// Request Flow: ILiturgyReadingService.GetReadingByIdAsync() -> ILiturgyReadingRepository.GetReadingByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A deleted reading is not found.
        /// Repository Interaction: Runs StoredProcedure.LiturgyReadingManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The reading, or null.
        /// </remarks>
        /// <param name="id">The reading identifier.</param>
        /// <returns>The reading or null.</returns>
        Task<LiturgyReadingResult?> GetReadingByIdAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a reading.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ILiturgyReadingService.AddReadingAsync() -> ILiturgyReadingRepository.AddReadingAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as CreatedBy; the procedure refuses a date that already has a reading.
        /// Repository Interaction: Runs StoredProcedure.LiturgyReadingManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a negative LiturgyReadingSaveStatus.
        /// </remarks>
        /// <param name="input">The values of the new reading.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<LiturgyReadingSaveResult> AddReadingAsync(LiturgyReadingDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a reading.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ILiturgyReadingService.UpdateReadingAsync() -> ILiturgyReadingRepository.UpdateReadingAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; the procedure refuses a date that another reading already has.
        /// Repository Interaction: Runs StoredProcedure.LiturgyReadingManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a LiturgyReadingSaveStatus.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome of the update.</returns>
        Task<LiturgyReadingSaveResult> UpdateReadingAsync(LiturgyReadingUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a reading.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid and the popup.
        /// Request Flow: ILiturgyReadingService.DeleteReadingAsync() -> ILiturgyReadingRepository.DeleteReadingAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; a deleted reading frees its date.
        /// Repository Interaction: Runs StoredProcedure.LiturgyReadingManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a LiturgyReadingSaveStatus.
        /// </remarks>
        /// <param name="id">The reading identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<LiturgyReadingSaveResult> DeleteReadingAsync(int id);

        #endregion DELETE Methods
    }
}
