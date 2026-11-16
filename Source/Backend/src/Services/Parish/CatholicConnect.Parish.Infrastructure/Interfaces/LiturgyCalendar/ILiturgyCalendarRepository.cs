namespace CatholicConnect.Parish.Infrastructure.Interfaces.LiturgyCalendar
{
    /// <summary>
    /// Data access of the liturgy calendar (Parish.usp_LiturgyCalendar_Get): the readings of the Acutis portal, read only.
    /// </summary>
    public interface ILiturgyCalendarRepository
    {
        /// <summary>Reads the live readings between two dates.</summary>
        /// <param name="query">The first and the last day.</param>
        /// <returns>The readings by date.</returns>
        Task<List<LiturgyReadingResult>> GetReadingsAsync(LiturgyCalendarQueryDTO query);
    }
}
