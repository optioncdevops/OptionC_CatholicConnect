namespace CatholicConnect.Parish.Application.Contracts.ParishCalendar
{
    /// <summary>
    /// Business logic of the Parish Calendar (menu "Parish Calendar", feature 58) for the signed-in user's parish.
    /// </summary>
    public interface IParishCalendarService
    {
        /// <summary>Returns every entry of the parish in a date range.</summary>
        /// <param name="query">The first and the last day.</param>
        /// <returns>ResultArgs containing the entries.</returns>
        Task<ResultArgs> GetCalendarAsync(ParishCalendarQueryDTO query);

        /// <summary>Returns the active categories.</summary>
        /// <returns>ResultArgs containing the categories.</returns>
        Task<ResultArgs> GetCategoriesAsync();

        /// <summary>Returns one calendar item.</summary>
        /// <param name="id">The item identifier.</param>
        /// <returns>ResultArgs containing the item.</returns>
        Task<ResultArgs> GetCalendarItemAsync(int id);

        /// <summary>Adds a calendar item.</summary>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddCalendarItemAsync(CalendarItemDTO input);

        /// <summary>Updates a calendar item.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateCalendarItemAsync(CalendarItemUpdateDTO input);

        /// <summary>Deletes a calendar item.</summary>
        /// <param name="id">The item identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteCalendarItemAsync(int id);
    }
}
