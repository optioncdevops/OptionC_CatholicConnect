namespace CatholicConnect.Congregation.Infrastructure.Models.Input.Report
{
    /// <summary>
    /// The query of Report/GetSummary: the columns of the Diocese summary query. A type of its own so the portal validator (which refuses the congregation type filter: the
    /// token's congregation is fixed) is chosen for it; the congregation, province and house come from the token.
    /// </summary>
    public class ReportSummaryQueryDTO: CongregationSummaryQueryDTO
    {
    }

    /// <summary>
    /// The query of Report/GetAwayMembers: the columns of the Diocese away members query, with its own portal validator (no congregation type filter).
    /// </summary>
    public class ReportAwayQueryDTO: CongregationAwayQueryDTO
    {
    }

    /// <summary>
    /// The query of Report/GetAssignmentsEnding: the columns of the Diocese assignments ending query, with its own portal validator (no congregation type filter).
    /// </summary>
    public class ReportAssignmentEndingQueryDTO: CongregationAssignmentEndingQueryDTO
    {
    }
}
