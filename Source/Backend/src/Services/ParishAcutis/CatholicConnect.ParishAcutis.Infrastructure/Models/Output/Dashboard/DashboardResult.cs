namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.Dashboard
{
    /// <summary>
    /// The counts of one kind of record on the dashboard: the total and the number in each Customers Type. Mapped by Dapper from one result set of
    /// ParishAcutis.usp_Dashboard_Manage (ActionId 1).
    /// </summary>
    public class DashboardCountResult
    {
        /// <summary>
        /// Gets or sets the number of records that are not deleted.
        /// </summary>
        public int Total { get; set; }

        /// <summary>
        /// Gets or sets the number of Active Customers (Customers Type 1).
        /// </summary>
        public int ActiveCustomers { get; set; }

        /// <summary>
        /// Gets or sets the number of Non-Customers (Customers Type 2).
        /// </summary>
        public int NonCustomers { get; set; }

        /// <summary>
        /// Gets or sets the number of Former Customers (Customers Type 3).
        /// </summary>
        public int FormerCustomers { get; set; }

        /// <summary>
        /// Gets or sets the number of Temporarily Closed records (Customers Type 4).
        /// </summary>
        public int TemporarilyClosed { get; set; }
    }

    /// <summary>
    /// The dashboard figures: the dioceses and the main parishes, each with the total and the split by Customers Type.
    /// </summary>
    public class DashboardSummaryResult
    {
        /// <summary>
        /// Gets or sets the counts of the dioceses.
        /// </summary>
        public DashboardCountResult Dioceses { get; set; } = new();

        /// <summary>
        /// Gets or sets the counts of the parishes (main parishes; mission parishes are not counted).
        /// </summary>
        public DashboardCountResult Parishes { get; set; } = new();
    }
}
