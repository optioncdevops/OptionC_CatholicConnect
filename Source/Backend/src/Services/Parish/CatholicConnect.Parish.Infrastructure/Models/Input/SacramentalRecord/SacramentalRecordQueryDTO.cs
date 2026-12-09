namespace CatholicConnect.Parish.Infrastructure.Models.Input.SacramentalRecord
{
    /// <summary>
    /// Query of the Sacramental Records page: the member filter. The list is the entries of one family (a few dozen at most), returned whole, so it carries no
    /// paging. Bound from the query string of SacramentalRecordController.GetMySacramentalRecords.
    /// </summary>
    public class SacramentalRecordQueryDTO
    {
        /// <summary>
        /// Gets or sets the member the list is limited to (one of the viewable members), or null for every viewable member.
        /// </summary>
        public int? MemberId { get; set; }
    }
}
