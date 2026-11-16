namespace CatholicConnect.Diocese.Infrastructure.Models.Input.MinistryGroup
{
    /// <summary>
    /// Query of "my groups": paging, search (prefix of the name) and sort (name, kind, establishedOn). The person is the signed-in user, never part of the query.
    /// </summary>
    public class MinistryGroupQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Query of one page of the details of a group (members, activities or minutes): the group and the paging, search and sort values of that page.
    /// </summary>
    public class MinistryGroupDetailQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the group (the ministry) whose page is read.
        /// </summary>
        public int MinistryId { get; set; }
    }
}
