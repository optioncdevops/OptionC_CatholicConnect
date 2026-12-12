namespace CatholicConnect.Parish.Infrastructure.Models.Input.Prayer
{
    /// <summary>
    /// A passage of a reading plan to mark read or unread. The parish and the user are the token's.
    /// </summary>
    public class ReadingPlanItemDTO
    {
        /// <summary>Gets or sets the reading plan identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the position of the passage in the plan (1 to the number of passages).</summary>
        public int Position { get; set; }
    }
}
