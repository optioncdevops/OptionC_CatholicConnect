namespace CatholicConnect.Parish.Infrastructure.Models.Input.Prayer
{
    /// <summary>
    /// The paging of the novena list.
    /// </summary>
    public class NovenaQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// The identifier of a novena.
    /// </summary>
    public class NovenaIdDTO
    {
        /// <summary>Gets or sets the novena identifier.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The reminder time and the intention of a member for a novena (join and update). The parish and the user are the token's.
    /// </summary>
    public class NovenaJoinDTO: NovenaIdDTO
    {
        /// <summary>Gets or sets the reminder time of day ("19:00"), empty for no reminder.</summary>
        public string ReminderTime { get; set; } = string.Empty;

        /// <summary>Gets or sets the intention of the member (optional).</summary>
        public string Intention { get; set; } = string.Empty;
    }

    /// <summary>
    /// A day of a novena to check off or take off.
    /// </summary>
    public class NovenaDayDTO: NovenaIdDTO
    {
        /// <summary>Gets or sets the day number (1 to the number of days of the novena).</summary>
        public int DayNo { get; set; }
    }
}
