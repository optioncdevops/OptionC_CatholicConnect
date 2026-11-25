namespace CatholicConnect.Congregation.Infrastructure.Models.Output.Dashboard
{
    /// <summary>
    /// The counts of Dashboard/GetDashboard in the token's scope (Congregation.usp_Portal_Manage ActionId 1).
    /// </summary>
    public class DashboardResult
    {
        /// <summary>Gets or sets the number of dioceses where the congregation is present (active presences).</summary>
        public int DioceseCount { get; set; }

        /// <summary>Gets or sets the number of active houses.</summary>
        public int HouseCount { get; set; }

        /// <summary>Gets or sets the number of live members (status Active to Exclaustrated); a Local Superior: the current residents of the house.</summary>
        public int MemberCount { get; set; }

        /// <summary>Gets or sets the number of members in formation (the RC3 rule).</summary>
        public int InFormationCount { get; set; }

        /// <summary>Gets or sets the number of members away now.</summary>
        public int AwayNowCount { get; set; }

        /// <summary>Gets or sets the number of members whose expected return date has passed.</summary>
        public int OverdueCount { get; set; }

        /// <summary>Gets or sets the number of proposals waiting for a diocese's approval (0 until RC8).</summary>
        public int PendingApprovalCount { get; set; }
    }
}
