namespace CatholicConnect.JobPortal.API.Constants
{
    /// <summary>
    /// The action names of the phase JP6 actions (JobAlertController and JobSearchController.GetJobsForYou). They belong in ApiActionName.JobPortal of
    /// CatholicConnect.Unified (rule 0.22); this build was not allowed to change a shared project, so they are kept here as HiringActionName is (a recorded
    /// deviation, known-deviations.md). The values are the action names, so the routes do not change when they move.
    /// </summary>
    public static class AlertActionName
    {
        /// <summary>Returns every job alert of the signed-in Job Seeker (JobAlertController).</summary>
        public const string GetJobAlerts = nameof(GetJobAlerts);

        /// <summary>Returns one job alert of the signed-in Job Seeker (JobAlertController).</summary>
        public const string GetJobAlert = nameof(GetJobAlert);

        /// <summary>Returns one page of the jobs a job alert found that are visible now (JobAlertController).</summary>
        public const string GetJobAlertJobs = nameof(GetJobAlertJobs);

        /// <summary>Saves a new job alert (JobAlertController).</summary>
        public const string AddJobAlert = nameof(AddJobAlert);

        /// <summary>Updates a job alert (JobAlertController).</summary>
        public const string UpdateJobAlert = nameof(UpdateJobAlert);

        /// <summary>Pauses or resumes a job alert (JobAlertController).</summary>
        public const string SetJobAlertPaused = nameof(SetJobAlertPaused);

        /// <summary>Deletes a job alert (JobAlertController).</summary>
        public const string DeleteJobAlert = nameof(DeleteJobAlert);

        /// <summary>Returns one page of Jobs for You (JobSearchController).</summary>
        public const string GetJobsForYou = nameof(GetJobsForYou);
    }
}
