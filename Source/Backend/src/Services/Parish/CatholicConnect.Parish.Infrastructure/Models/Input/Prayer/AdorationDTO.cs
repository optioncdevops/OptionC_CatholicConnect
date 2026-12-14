namespace CatholicConnect.Parish.Infrastructure.Models.Input.Prayer
{
    /// <summary>
    /// Query of the adoration hours: the day, or the next day with hours when omitted.
    /// </summary>
    public class AdorationQueryDTO
    {
        /// <summary>Gets or sets the day to read; only the date part is used.</summary>
        public DateTime? Date { get; set; }
    }

    /// <summary>
    /// Input of an adoration sign-up: the hour.
    /// </summary>
    public class AdorationDTO
    {
        /// <summary>Gets or sets the adoration hour identifier.</summary>
        public int Id { get; set; }
    }
}
