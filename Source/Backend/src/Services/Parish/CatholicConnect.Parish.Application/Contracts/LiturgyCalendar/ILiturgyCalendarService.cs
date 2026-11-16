namespace CatholicConnect.Parish.Application.Contracts.LiturgyCalendar
{
    /// <summary>
    /// Business operations of the liturgy calendar (the readings of the Acutis portal, read only).
    /// </summary>
    public interface ILiturgyCalendarService
    {
        /// <summary>Returns the readings between two dates.</summary>
        /// <param name="query">The first and the last day.</param>
        /// <returns>ResultArgs containing the readings.</returns>
        Task<ResultArgs> GetCalendarAsync(LiturgyCalendarQueryDTO query);
    }
}
