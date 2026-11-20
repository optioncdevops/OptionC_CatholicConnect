namespace CatholicConnect.Diocese.Infrastructure.Models.Input.CongregationPortal
{
    /// <summary>
    /// The query of PortalReport/GetSummary: the columns of the Diocese summary query. A type of its own so the portal validator (which refuses the congregation type filter: the
    /// token's congregation is fixed) is chosen for it; the congregation, province and house come from the token.
    /// </summary>
    public class PortalSummaryQueryDTO: CongregationSummaryQueryDTO
    {
    }

    /// <summary>
    /// The query of PortalReport/GetAwayMembers: the columns of the Diocese away members query, with its own portal validator (no congregation type filter).
    /// </summary>
    public class PortalAwayQueryDTO: CongregationAwayQueryDTO
    {
    }

    /// <summary>
    /// The query of PortalReport/GetAssignmentsEnding: the columns of the Diocese assignments ending query, with its own portal validator (no congregation type filter).
    /// </summary>
    public class PortalAssignmentEndingQueryDTO: CongregationAssignmentEndingQueryDTO
    {
    }
}
