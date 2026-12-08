namespace CatholicConnect.Institution.Infrastructure.Models.Output.Dashboard
{
    /// <summary>
    /// The counts of the Dashboard of the Institution portal (Institution.usp_Dashboard_Get, script 830; README section 9).
    /// </summary>
    public class DashboardResult
    {
        /// <summary>Gets or sets the current staff rows.</summary>
        public int CurrentStaff { get; set; }

        /// <summary>Gets or sets the current staff rows whose login is active.</summary>
        public int SignInStaff { get; set; }

        /// <summary>Gets or sets the live documents.</summary>
        public int Documents { get; set; }

        /// <summary>Gets or sets the live documents whose Valid To falls within the next 90 days.</summary>
        public int DocumentsExpiring { get; set; }

        /// <summary>Gets or sets the active job roles.</summary>
        public int JobRoles { get; set; }
    }
}
