namespace CatholicConnect.JobPortal.Infrastructure.Models.Input.Job
{
    /// <summary>
    /// Input DTO of a new job (JobController.SaveJob): the fields of the job post (README section 3.4). The posting unit, the poster and the audit columns are the
    /// server's (the token's account, re-checked by the procedure), never values of the request. Saved as a Draft.
    /// </summary>
    public class JobDTO
    {
        /// <summary>
        /// Gets or sets the kind of the hiring unit: 1 diocese, 2 parish, 3 school (HiringKind).
        /// </summary>
        public int HiringKind { get; set; }

        /// <summary>
        /// Gets or sets the id of the hiring unit: the poster's own unit (checked by the procedure).
        /// </summary>
        public int HiringId { get; set; }

        /// <summary>
        /// Gets or sets the Curia office (a diocese job only; dropped for any other unit), at most 150 characters.
        /// </summary>
        public string? CuriaOffice { get; set; }

        /// <summary>
        /// Gets or sets the job title (1 to 150 characters).
        /// </summary>
        public string? Title { get; set; }

        /// <summary>
        /// Gets or sets the category (JobPortal.JobCategory id).
        /// </summary>
        public int CategoryId { get; set; }

        /// <summary>
        /// Gets or sets the employment type (JobPortal.EmploymentType id).
        /// </summary>
        public int EmploymentTypeId { get; set; }

        /// <summary>
        /// Gets or sets the number of openings (1 to 999).
        /// </summary>
        public int Openings { get; set; } = 1;

        /// <summary>
        /// Gets or sets About the Role (rich text, required; sanitised by the service).
        /// </summary>
        public string? AboutRole { get; set; }

        /// <summary>
        /// Gets or sets the responsibilities (rich text, optional).
        /// </summary>
        public string? Responsibilities { get; set; }

        /// <summary>
        /// Gets or sets the required qualifications (rich text, optional).
        /// </summary>
        public string? RequiredQualifications { get; set; }

        /// <summary>
        /// Gets or sets the preferred qualifications (rich text, optional).
        /// </summary>
        public string? PreferredQualifications { get; set; }

        /// <summary>
        /// Gets or sets the benefits (rich text, optional).
        /// </summary>
        public string? Benefits { get; set; }

        /// <summary>
        /// Gets or sets the experience level (JobPortal.ExperienceLevel id), or null.
        /// </summary>
        public int? ExperienceLevelId { get; set; }

        /// <summary>
        /// Gets or sets the education level (JobPortal.EducationLevel id), or null.
        /// </summary>
        public int? EducationLevelId { get; set; }

        /// <summary>
        /// Gets or sets the workplace type (JobPortal.WorkplaceType id: on-site, hybrid, remote).
        /// </summary>
        public int WorkplaceTypeId { get; set; }

        /// <summary>
        /// Gets or sets the location (1 to 200 characters).
        /// </summary>
        public string? Location { get; set; }

        /// <summary>
        /// Gets or sets the lowest salary, or null.
        /// </summary>
        public decimal? SalaryFrom { get; set; }

        /// <summary>
        /// Gets or sets the highest salary, or null.
        /// </summary>
        public decimal? SalaryTo { get; set; }

        /// <summary>
        /// Gets or sets the currency code (three capital letters; USD when empty).
        /// </summary>
        public string? CurrencyCode { get; set; }

        /// <summary>
        /// Gets or sets the salary period: 1 per hour, 2 per month, 3 per year (required when a salary is given).
        /// </summary>
        public int? SalaryPer { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether seekers see the salary.
        /// </summary>
        public bool ShowSalary { get; set; }

        /// <summary>
        /// Gets or sets the start date, or null.
        /// </summary>
        public DateTime? StartDate { get; set; }

        /// <summary>
        /// Gets or sets the closing date (required; today or later anywhere).
        /// </summary>
        public DateTime? ClosingDate { get; set; }

        /// <summary>
        /// Gets or sets the contact person's name, or null.
        /// </summary>
        public string? ContactName { get; set; }

        /// <summary>
        /// Gets or sets the e-mail shown for the contact person, or null.
        /// </summary>
        public string? ContactEmail { get; set; }

        /// <summary>
        /// Gets or sets the phone shown for the contact person, or null.
        /// </summary>
        public string? ContactPhone { get; set; }

        /// <summary>
        /// Gets or sets how to apply: 1 in Job Portal, 2 on the employer's website (ApplyMethod).
        /// </summary>
        public int ApplyMethod { get; set; } = 1;

        /// <summary>
        /// Gets or sets the https link of the employer's application page (required with ApplyMethod 2, dropped otherwise).
        /// </summary>
        public string? ApplyUrl { get; set; }

        /// <summary>
        /// Gets or sets the résumé mode of the application form: 1 Required, 2 Optional, 3 Hidden.
        /// </summary>
        public int ResumeMode { get; set; } = 1;

        /// <summary>
        /// Gets or sets the cover letter mode of the application form: 1 Required, 2 Optional, 3 Hidden.
        /// </summary>
        public int CoverLetterMode { get; set; } = 2;

        /// <summary>
        /// Gets or sets the ids of the chosen skills (at most 20, unique, above 0; skills are a fixed list, JP1c: an id must be a listed skill, or on an edit
        /// a skill the job already has that is no longer listed).
        /// </summary>
        public List<int> SkillIds { get; set; } = [];

        /// <summary>
        /// Gets or sets the languages (at most 10).
        /// </summary>
        public List<string> Languages { get; set; } = [];

        /// <summary>
        /// Gets or sets the requirements the employer states (at most 20 lines).
        /// </summary>
        public List<string> Requirements { get; set; } = [];
    }

    /// <summary>
    /// Input DTO of a job change (JobController.UpdateJob): the job id and the fields of JobDTO. A Draft, Scheduled or Open job may be changed.
    /// </summary>
    public class JobUpdateDTO: JobDTO
    {
        /// <summary>
        /// Gets or sets the job id.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of My Jobs (JobController.GetMyJobs): the shared paging, search (title, hiring unit, employment type, location, state, closing date, created date) and sort values (Title, ClosingDate, State, CreatedAt) and the state filter.
    /// The unit is the token account's.
    /// </summary>
    public class JobQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the state filter: 1 Draft, 2 Scheduled, 3 Open, 4 Closed, or null for every state.
        /// </summary>
        public int? State { get; set; }

        /// <summary>
        /// Gets or sets how many minutes the poster's clock is ahead of UTC, so a searched created date is the date the list shows; 0 is UTC.
        /// </summary>
        public int UtcOffsetMinutes { get; set; }
    }

    /// <summary>
    /// Input DTO naming one job (JobController.CloseJob and DuplicateJob).
    /// </summary>
    public class JobIdDTO
    {
        /// <summary>
        /// Gets or sets the job id.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO of JobController.PublishJob: the job and the publish date (null or a past moment publishes now; a future moment schedules it).
    /// </summary>
    public class JobPublishDTO: JobIdDTO
    {
        /// <summary>
        /// Gets or sets the moment the job becomes visible (UTC), or null for now.
        /// </summary>
        public DateTime? PublishAt { get; set; }
    }

    /// <summary>
    /// Input DTO of JobController.ReopenJob: the job and its new closing date.
    /// </summary>
    public class JobReopenDTO: JobIdDTO
    {
        /// <summary>
        /// Gets or sets the new closing date (today or later anywhere).
        /// </summary>
        public DateTime? ClosingDate { get; set; }
    }

    /// <summary>
    /// Input DTO of a file of a job (multipart): the job and the uploaded file. The stored name is the server's.
    /// </summary>
    public class JobFileUploadDTO
    {
        /// <summary>
        /// Gets or sets the job id.
        /// </summary>
        public int JobId { get; set; }

        /// <summary>
        /// Gets or sets the uploaded file.
        /// </summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// Input DTO of the cover photo of a job (JobController.SaveJobCover): JPEG, PNG or WebP up to 2 MB (JP-D21).
    /// </summary>
    public class JobCoverDTO: JobFileUploadDTO
    {
    }

    /// <summary>
    /// Input DTO of the job-description file of a job (JobController.SaveJobFile): PDF up to 5 MB (JP-D21).
    /// </summary>
    public class JobDescriptionFileDTO: JobFileUploadDTO
    {
    }

    /// <summary>
    /// The stored file of a job the service records (IJobRepository.SetJobFileAsync): never bound from a request, the names are the server's.
    /// </summary>
    public class JobStoredFileDTO
    {
        /// <summary>
        /// Gets or sets the job id.
        /// </summary>
        public int JobId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the file is the cover photo (true) or the job-description file (false).
        /// </summary>
        public bool IsCover { get; set; }

        /// <summary>
        /// Gets or sets the stored file name (a server-chosen GUID name), or null to remove the file.
        /// </summary>
        public string? FileName { get; set; }

        /// <summary>
        /// Gets or sets the name the job-description file is downloaded as (the poster's file name), or null.
        /// </summary>
        public string? FileTitle { get; set; }
    }
}
