namespace CatholicConnect.JobPortal.API.Constants
{
    /// <summary>
    /// The action names of the phase JP9 dashboards (DashboardController). They belong in ApiActionName.JobPortal of CatholicConnect.Unified (rule 0.22); this
    /// build was not allowed to change a shared project, so they are kept here as HiringActionName, AlertActionName and TalentActionName are (a recorded
    /// deviation, known-deviations.md). The values are the action names, so the routes do not change when they move.
    /// </summary>
    public static class DashboardActionName
    {
        /// <summary>Returns the poster dashboard (DashboardController).</summary>
        public const string GetPosterDashboard = nameof(GetPosterDashboard);

        /// <summary>Returns the seeker dashboard (DashboardController).</summary>
        public const string GetSeekerDashboard = nameof(GetSeekerDashboard);
    }
}
