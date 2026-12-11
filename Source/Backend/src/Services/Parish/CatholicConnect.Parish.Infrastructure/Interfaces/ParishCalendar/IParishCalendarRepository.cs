namespace CatholicConnect.Parish.Infrastructure.Interfaces.ParishCalendar
{
    /// <summary>
    /// Data access of the Parish Calendar (Parish.usp_ParishCalendar_Manage) for the signed-in user's parish.
    /// </summary>
    public interface IParishCalendarRepository
    {
        /// <summary>Reads every entry of the parish in a date range.</summary>
        /// <param name="query">The first and the last day.</param>
        /// <returns>The entries by day and time.</returns>
        Task<List<ParishCalendarEntryResult>> GetCalendarAsync(ParishCalendarQueryDTO query);

        /// <summary>Reads the active categories.</summary>
        /// <returns>The categories in display order.</returns>
        Task<List<CalendarCategoryResult>> GetCategoriesAsync();

        /// <summary>Reads one calendar item.</summary>
        /// <param name="id">The item identifier.</param>
        /// <returns>The item, or null.</returns>
        Task<CalendarItemResult?> GetByIdAsync(int id);

        /// <summary>Adds a calendar item.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        Task<CalendarItemSaveResult> AddAsync(CalendarItemDTO input);

        /// <summary>Updates a calendar item.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        Task<CalendarItemSaveResult> UpdateAsync(CalendarItemUpdateDTO input);

        /// <summary>Deletes (soft delete) a calendar item.</summary>
        /// <param name="id">The item identifier.</param>
        /// <returns>The outcome.</returns>
        Task<CalendarItemSaveResult> DeleteAsync(int id);
    }
}
