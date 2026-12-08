namespace CatholicConnect.JobPortal.Infrastructure.Models.Output.Job
{
    /// <summary>
    /// One row of My Jobs (JobPortal.usp_Job_Manage ActionId 5); the base of the full job (JobResult).
    /// </summary>
    public class JobListResult
    {
        /// <summary>
        /// Gets or sets the job id.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the job title.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the hiring unit, as saved with the job.
        /// </summary>
        public string HiringName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the employment type name.
        /// </summary>
        public string EmploymentTypeName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the location.
        /// </summary>
        public string Location { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets how to apply: 1 in Job Portal, 2 on the employer's website.
        /// </summary>
        public int ApplyMethod { get; set; }

        /// <summary>
        /// Gets or sets the state read from the status and the dates: 1 Draft, 2 Scheduled, 3 Open, 4 Closed (JobState).
        /// </summary>
        public int State { get; set; }

        /// <summary>
        /// Gets or sets the closing date.
        /// </summary>
        public DateTime ClosingDate { get; set; }

        /// <summary>
        /// Gets or sets the moment the job is or was published (UTC), or null for a Draft.
        /// </summary>
        public DateTime? PublishAt { get; set; }

        /// <summary>
        /// Gets or sets the moment the job was created (UTC).
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the job has a cover photo (JobController.GetJobCover serves it).
        /// </summary>
        public bool HasCover { get; set; }
    }

    /// <summary>
    /// The full job for the poster's Edit Job and Job Details pages (JobPortal.usp_Job_Manage ActionId 4, four result sets). The stored file names stay on the server.
    /// </summary>
    public class JobResult: JobListResult
    {
        /// <summary>
        /// Gets or sets the kind of the hiring unit (HiringKind).
        /// </summary>
        public int HiringKind { get; set; }

        /// <summary>
        /// Gets or sets the id of the hiring unit.
        /// </summary>
        public int HiringId { get; set; }

        /// <summary>
        /// Gets or sets the Curia office (diocese jobs), or null.
        /// </summary>
        public string? CuriaOffice { get; set; }

        /// <summary>
        /// Gets or sets the category id.
        /// </summary>
        public int CategoryId { get; set; }

        /// <summary>
        /// Gets or sets the category name.
        /// </summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the employment type id.
        /// </summary>
        public int EmploymentTypeId { get; set; }

        /// <summary>
        /// Gets or sets the number of openings.
        /// </summary>
        public int Openings { get; set; }

        /// <summary>
        /// Gets or sets About the Role (sanitised HTML).
        /// </summary>
        public string AboutRole { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the responsibilities (sanitised HTML), or null.
        /// </summary>
        public string? Responsibilities { get; set; }

        /// <summary>
        /// Gets or sets the required qualifications (sanitised HTML), or null.
        /// </summary>
        public string? RequiredQualifications { get; set; }

        /// <summary>
        /// Gets or sets the preferred qualifications (sanitised HTML), or null.
        /// </summary>
        public string? PreferredQualifications { get; set; }

        /// <summary>
        /// Gets or sets the benefits (sanitised HTML), or null.
        /// </summary>
        public string? Benefits { get; set; }

        /// <summary>
        /// Gets or sets the experience level id, or null.
        /// </summary>
        public int? ExperienceLevelId { get; set; }

        /// <summary>
        /// Gets or sets the experience level name, or null.
        /// </summary>
        public string? ExperienceLevelName { get; set; }

        /// <summary>
        /// Gets or sets the education level id, or null.
        /// </summary>
        public int? EducationLevelId { get; set; }

        /// <summary>
        /// Gets or sets the education level name, or null.
        /// </summary>
        public string? EducationLevelName { get; set; }

        /// <summary>
        /// Gets or sets the workplace type id.
        /// </summary>
        public int WorkplaceTypeId { get; set; }

        /// <summary>
        /// Gets or sets the workplace type name.
        /// </summary>
        public string WorkplaceTypeName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the lowest salary, or null.
        /// </summary>
        public decimal? SalaryFrom { get; set; }

        /// <summary>
        /// Gets or sets the highest salary, or null.
        /// </summary>
        public decimal? SalaryTo { get; set; }

        /// <summary>
        /// Gets or sets the currency code.
        /// </summary>
        public string CurrencyCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the salary period (1 per hour, 2 per month, 3 per year), or null.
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
        /// Gets or sets the stored status: 1 Draft, 2 Published, 3 Closed by hand (State is what the pages show).
        /// </summary>
        public int Status { get; set; }

        /// <summary>
        /// Gets or sets the moment the job was closed by hand (UTC), or null.
        /// </summary>
        public DateTime? ClosedAt { get; set; }

        /// <summary>
        /// Gets or sets the contact person's name, or null.
        /// </summary>
        public string? ContactName { get; set; }

        /// <summary>
        /// Gets or sets the contact e-mail, or null.
        /// </summary>
        public string? ContactEmail { get; set; }

        /// <summary>
        /// Gets or sets the contact phone, or null.
        /// </summary>
        public string? ContactPhone { get; set; }

        /// <summary>
        /// Gets or sets the link of the employer's application page (ApplyMethod 2), or null.
        /// </summary>
        public string? ApplyUrl { get; set; }

        /// <summary>
        /// Gets or sets the résumé mode (1 Required, 2 Optional, 3 Hidden).
        /// </summary>
        public int ResumeMode { get; set; }

        /// <summary>
        /// Gets or sets the cover letter mode (1 Required, 2 Optional, 3 Hidden).
        /// </summary>
        public int CoverLetterMode { get; set; }

        /// <summary>
        /// Gets or sets how many times seekers opened the employer's link.
        /// </summary>
        public int ExternalClickCount { get; set; }

        /// <summary>
        /// Gets or sets the stored name of the cover photo (server only), or null.
        /// </summary>
        [JsonIgnore]
        public string? CoverFileName { get; set; }

        /// <summary>
        /// Gets or sets the stored name of the job-description file (server only), or null.
        /// </summary>
        [JsonIgnore]
        public string? DescriptionFileName { get; set; }

        /// <summary>
        /// Gets or sets the name the job-description file is downloaded as, or null when there is none.
        /// </summary>
        public string? DescriptionFileTitle { get; set; }

        /// <summary>
        /// Gets or sets the stored name of the employer logo of the posting unit (server only), or null.
        /// </summary>
        [JsonIgnore]
        public string? EmployerLogoFileName { get; set; }

        /// <summary>
        /// Gets a value indicating whether the posting unit has a logo (EmployerController.GetEmployerLogo serves it; the page shows it when there is no cover).
        /// </summary>
        public bool HasEmployerLogo => EmployerLogoFileName is not null;

        /// <summary>
        /// Gets or sets the name of the poster who created the job.
        /// </summary>
        public string PostedByName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the moment of the last change (UTC), or null.
        /// </summary>
        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// Gets or sets the skills, in the poster's order, each with its id, name and whether it is still listed.
        /// </summary>
        public List<JobSkillResult> Skills { get; set; } = [];

        /// <summary>
        /// Gets or sets the languages, in the poster's order.
        /// </summary>
        public List<string> Languages { get; set; } = [];

        /// <summary>
        /// Gets or sets the requirements the employer states, in the poster's order.
        /// </summary>
        public List<string> Requirements { get; set; } = [];
    }

    /// <summary>
    /// The outcome of a write action of JobPortal.usp_Job_Manage or usp_Employer_Manage: the Result code (JobManageStatus, or the new id) and the stored file names
    /// the service removes or copies.
    /// </summary>
    public class JobManageResult
    {
        /// <summary>
        /// Gets or sets the result: a new id or 1 when done, a negative JobManageStatus when refused.
        /// </summary>
        public int Result { get; set; }

        /// <summary>
        /// Gets or sets the file name the action replaced or removed (cover, job-description file, logo), or null.
        /// </summary>
        public string? OldFileName { get; set; }

        /// <summary>
        /// Gets or sets the cover photo of the deleted or duplicated job, or null.
        /// </summary>
        public string? CoverFileName { get; set; }

        /// <summary>
        /// Gets or sets the job-description file of the deleted or duplicated job, or null.
        /// </summary>
        public string? DescriptionFileName { get; set; }

        /// <summary>
        /// Gets or sets the shown name of the duplicated job's description file, or null.
        /// </summary>
        public string? DescriptionFileTitle { get; set; }
    }

    /// <summary>
    /// One id and name of a lookup of the job form (categories, employment types, workplace types, experience and education levels, skills).
    /// </summary>
    public class OptionResult
    {
        /// <summary>
        /// Gets or sets the id.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// One skill of a job (JobPortal.usp_Job_Manage ActionId 4): the id and name of the lookup and whether the skill is still listed.
    /// </summary>
    public class JobSkillResult: OptionResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the skill is still on the fixed list (false: kept on the job, shown as "No longer listed", never added again).
        /// </summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// One unit the poster may hire for (JobPortal.fn_PosterHiringUnit): the poster's unit first, then the institutions it sponsors.
    /// </summary>
    public class HiringUnitResult
    {
        /// <summary>
        /// Gets or sets the kind (HiringKind: 1 diocese, 2 parish, 3 organization, 4 institution).
        /// </summary>
        public int HiringKind { get; set; }

        /// <summary>
        /// Gets or sets the id.
        /// </summary>
        public int HiringId { get; set; }

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string HiringName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the location the job form proposes (city and state of the unit), or null.
        /// </summary>
        public string? DefaultLocation { get; set; }
    }

    /// <summary>
    /// The options of the job form (JobPortal.usp_Job_Manage ActionId 12, seven result sets).
    /// </summary>
    public class JobOptionsResult
    {
        /// <summary>
        /// Gets or sets what the poster may hire for.
        /// </summary>
        public List<HiringUnitResult> HiringUnits { get; set; } = [];

        /// <summary>
        /// Gets or sets the categories.
        /// </summary>
        public List<OptionResult> Categories { get; set; } = [];

        /// <summary>
        /// Gets or sets the employment types.
        /// </summary>
        public List<OptionResult> EmploymentTypes { get; set; } = [];

        /// <summary>
        /// Gets or sets the workplace types.
        /// </summary>
        public List<OptionResult> WorkplaceTypes { get; set; } = [];

        /// <summary>
        /// Gets or sets the experience levels.
        /// </summary>
        public List<OptionResult> ExperienceLevels { get; set; } = [];

        /// <summary>
        /// Gets or sets the education levels.
        /// </summary>
        public List<OptionResult> EducationLevels { get; set; } = [];

        /// <summary>
        /// Gets or sets the listed (active) skills, sorted by name (JP1c).
        /// </summary>
        public List<OptionResult> Skills { get; set; } = [];
    }
}
