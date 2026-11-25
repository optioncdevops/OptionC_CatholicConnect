namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.CongregationParishView
{
    /// <summary>
    /// Query of the two lists of the Religious Congregations page of the Parish portal (decision RC12): the shared paging, search and sort, and the optional type filter.
    /// Congregations tab: search the congregation name or abbreviation, sort name, type, link. Religious Serving Here tab: search the member's first or last name or the
    /// congregation name, sort member, congregation, place, role, startDate, expectedEndDate. Bound from the query string of ParishCongregationController.GetCongregations
    /// and GetReligiousServing; the parish and the diocese are the token's.
    /// </summary>
    public class CongregationParishViewQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the type filter (1 Men, 2 Women), or null for both.</summary>
        public byte? CongregationType { get; set; }
    }
}
