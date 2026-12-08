namespace CatholicConnect.Parish.Infrastructure.Models.Input.PersonSearch
{
    /// <summary>
    /// Query of the person picker: the kind of person, the paging and the search (prefix of the last or first name). Bound from the query string of the ministry
    /// person searches.
    /// </summary>
    public class PersonSearchQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the kind of person to search (PersonSearchType).</summary>
        public int PersonType { get; set; }
    }
}
