namespace CatholicConnect.JobPortal.Application.Constants
{
    /// <summary>
    /// The folders of the Job Portal files under ApplicationFilePath:Doc_BasePath (decisions JP-D11, JP-D21). Every file has a server-chosen name and is served only
    /// through the API after the ownership check; never under the gateway's wwwroot.
    /// </summary>
    public static class JobPortalFilePaths
    {
        /// <summary>The portal folder of the Job Portal API under the common document folder, passed to ServicesExtension.AddFileHandlerSetup, so every Job Portal
        /// file lives in {Doc_BasePath}\JobPortal. Kept in this service rather than in the shared FilePortalFolder (no shared-project change).</summary>
        public const string PortalFolder = "JobPortal";

        /// <summary>The logos of the posting units (JobPortal.Employer.LogoFileName).</summary>
        public const string EmployerLogoFolder = "Employers";

        /// <summary>The cover photos of the jobs (JobPortal.Job.CoverFileName).</summary>
        public const string JobCoverFolder = "Jobs/Covers";

        /// <summary>The job-description files of the jobs (JobPortal.Job.DescriptionFileName).</summary>
        public const string JobFileFolder = "Jobs/Descriptions";

        /// <summary>The résumés of the Job Seekers (JobPortal.Resume.FileName, phase JP3 D3-7); served only to the owner.</summary>
        public const string ResumeFolder = "Seekers/Resumes";

        /// <summary>The files of the applications (JobPortal.ApplicationFile.FileName, phase JP4 D4-8): the résumé copy and the file answers; never served to the
        /// seeker after the apply (JP5 serves them to the poster).</summary>
        public const string Applications = "Applications";

        /// <summary>The download name of a cover photo, before its extension (the stored name never leaves the API).</summary>
        public const string CoverDownloadName = "cover";

        /// <summary>The download name of an employer logo, before its extension (the stored name never leaves the API).</summary>
        public const string LogoDownloadName = "logo";

        /// <summary>The download name of a job-description file stored without a title.</summary>
        public const string DescriptionDownloadName = "job-description.pdf";

        /// <summary>The download name of an application's résumé whose display name has no usable character, before its extension (phase JP5, D5-13).</summary>
        public const string ResumeDownloadName = "resume";

        /// <summary>The download name of a file answer whose display name has no usable character, before its extension (phase JP5, D5-13).</summary>
        public const string AnswerFileDownloadName = "file";
    }
}
