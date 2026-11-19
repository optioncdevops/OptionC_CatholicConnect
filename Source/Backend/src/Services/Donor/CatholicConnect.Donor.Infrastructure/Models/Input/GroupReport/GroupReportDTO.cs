namespace CatholicConnect.Donor.Infrastructure.Models.Input.GroupReport
{
    /// <summary>
    /// Query DTO of the Donor Groups report and its export (legacy getgroupreport-details): the group (null = All), sortBy name (default) /
    /// active / inactive with the Family groups first; search = group name prefix.
    /// </summary>
    public class GroupReportQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the group (one of the picker's), or null for All.</summary>
        public int? GroupId { get; set; }
    }
}
