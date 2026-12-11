namespace CatholicConnect.JobPortal.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the job alerts and of the alert run (phase JP6, PHASE.md D6-2, D6-3, D6-9; scripts 727 to 729, 732, 736 and 737), shared by the validators, the controller
    /// and the parameters the repositories pass to the procedures (the JP0b / D5-16 pattern), so SQL and the API check the same value.
    /// </summary>
    public static class JobAlertLimits
    {
        /// <summary>The longest alert name (column JobPortal.JobAlert.Name, after trimming).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The longest search text of an alert (column JobPortal.JobAlert.Search; the Find Jobs search).</summary>
        public const int SearchMaxLength = JobSearchLimits.SearchMaxLength;

        /// <summary>The most alerts of one account (@AlertsMax of usp_JobAlert_Manage 1).</summary>
        public const int AlertsMax = 10;

        /// <summary>The most employment type ids of one alert (there are six employment types).</summary>
        public const int EmploymentTypeIdsMax = JobSearchLimits.EmploymentTypeIdsMax;

        /// <summary>The most workplace type ids of one alert (there are three workplace types).</summary>
        public const int WorkplaceTypeIdsMax = JobSearchLimits.WorkplaceTypeIdsMax;

        /// <summary>The most rows of one page of Alert Jobs and Jobs for You.</summary>
        public const int PageSizeMax = JobSearchLimits.PageSizeMax;

        /// <summary>The largest JSON body of an alert save or a pause, in bytes ([RequestSizeLimit]).</summary>
        public const int RequestMaxBytes = 16_384;

        /// <summary>The most jobs one run sends to one alert, the newest (@JobsPerRunMax of usp_AlertRun_Manage 3, D6-3).</summary>
        public const int JobsPerRunMax = 100;

        /// <summary>The failed runs in a row after which an alert is paused by the system (@FailMax, D6-9).</summary>
        public const int FailMax = 5;

        /// <summary>How long a failed alert waits before it is tried again, in minutes (@RetryMinutes, D6-9).</summary>
        public const int RetryMinutes = 60;

        /// <summary>The name of the lease row of the background worker (JobPortal.JobLease, seeded by script 727).</summary>
        public const string LeaseName = "JobPortalWorker";

        /// <summary>The longest lease holder (column JobPortal.JobLease.Holder).</summary>
        public const int HolderMaxLength = 100;

        /// <summary>The longest lease name (column JobPortal.JobLease.Name).</summary>
        public const int LeaseNameMaxLength = 50;
    }
}
