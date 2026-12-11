namespace CatholicConnect.Parish.Infrastructure.Models.Input.Prayer
{
    /// <summary>
    /// The query every staff people list shares: paging, search on name, sort by name or joinedAt, and the novena or adoration hour whose people are listed.
    /// </summary>
    public class ContentPeopleQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the identifier of the novena or the adoration hour.</summary>
        public int Id { get; set; }
    }
}
