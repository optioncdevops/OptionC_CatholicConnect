namespace CatholicConnect.Parish.Infrastructure.Models.Input.Prayer
{
    /// <summary>
    /// The paging of the prayer journal list.
    /// </summary>
    public class JournalQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// A prayer journal entry of a member. The parish and the user are the token's.
    /// </summary>
    public class JournalEntryDTO
    {
        /// <summary>Gets or sets the text of the entry.</summary>
        public string Entry { get; set; } = string.Empty;
    }
}
