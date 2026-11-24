namespace CatholicConnect.Congregation.Infrastructure.Models.Output.Work
{
    /// <summary>
    /// A row of Work/GetWorks (Congregation.usp_Work_Manage ActionId 5): the Diocese work row plus the diocese.
    /// </summary>
    public class WorkListResult: CongregationWorkListResult
    {
        /// <summary>Gets or sets the diocese of the work's presence.</summary>
        public string DioceseName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The answer of Work/GetWorkOptions (ActionId 6): the work types and at most 20 parishes of the presence's diocese.
    /// </summary>
    public class WorkOptionsResult
    {
        /// <summary>Gets or sets the active work types.</summary>
        public IReadOnlyList<CongregationLookupOptionResult> WorkTypes { get; set; } = [];

        /// <summary>Gets or sets the parishes of the presence's diocese (empty without a presence).</summary>
        public IReadOnlyList<CongregationParishOptionResult> Parishes { get; set; } = [];
    }
}
