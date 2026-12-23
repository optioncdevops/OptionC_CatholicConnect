namespace CatholicConnect.JobPortal.Infrastructure.Models.Output.JobSearch
{
    /// <summary>
    /// The columns a seeker sees of every job, on a card and on the job page (JobPortal.fn_JobCard, usp_JobSearch_Manage 3). The salary fields are null unless the
    /// job shows its salary.
    /// </summary>
    public class JobSummaryResult
    {
        /// <summary>Gets or sets the job id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the job title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the hiring unit.</summary>
        public string HiringName { get; set; } = string.Empty;

        /// <summary>Gets or sets the kind of the hiring unit (1 diocese, 2 parish, 3 school).</summary>
        public int HiringKind { get; set; }

        /// <summary>Gets or sets the category name.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the employment type name.</summary>
        public string EmploymentTypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the workplace type name.</summary>
        public string WorkplaceTypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the location.</summary>
        public string Location { get; set; } = string.Empty;

        /// <summary>Gets or sets the lowest salary, or null.</summary>
        public decimal? SalaryFrom { get; set; }

        /// <summary>Gets or sets the highest salary, or null.</summary>
        public decimal? SalaryTo { get; set; }

        /// <summary>Gets or sets the currency code, or null.</summary>
        public string? CurrencyCode { get; set; }

        /// <summary>Gets or sets the salary period, or null.</summary>
        public int? SalaryPer { get; set; }

        /// <summary>Gets or sets when the job was posted (UTC).</summary>
        public DateTime PostedAt { get; set; }

        /// <summary>Gets or sets the closing date.</summary>
        public DateTime ClosingDate { get; set; }

        /// <summary>Gets or sets a value indicating whether the job has a cover photo.</summary>
        public bool HasCover { get; set; }
    }

    /// <summary>
    /// One job card of Find Jobs, the employer's jobs and Similar Jobs (PHASE.md D4-2): the summary and the seeker's own marks.
    /// </summary>
    public class JobCardResult: JobSummaryResult
    {
        /// <summary>Gets or sets a value indicating whether the seeker saved the job.</summary>
        public bool IsSaved { get; set; }

        /// <summary>Gets or sets a value indicating whether the seeker applied to the job in Job Portal.</summary>
        public bool HasApplied { get; set; }

        /// <summary>Gets or sets the status of the seeker's application (ApplicationStatus, 1 Applied to 5 Withdrawn), or null when there is none.</summary>
        public int? ApplicationStatus { get; set; }
    }

    /// <summary>
    /// One card of Saved Jobs (usp_SavedJob_Manage 3): the job card and when it was saved.
    /// </summary>
    public class SavedJobCardResult: JobCardResult
    {
        /// <summary>Gets or sets when the job was saved (UTC).</summary>
        public DateTime SavedAt { get; set; }
    }

    /// <summary>
    /// One card of Recently Viewed (usp_SavedJob_Manage 4): the job card and when it was last viewed.
    /// </summary>
    public class ViewedJobCardResult: JobCardResult
    {
        /// <summary>Gets or sets when the job was last viewed (UTC).</summary>
        public DateTime ViewedAt { get; set; }
    }

    /// <summary>
    /// Why a job is on Jobs for You (the "reasons" of GetJobsForYou, phase JP6 D6-11); the frontend turns them into Title Case chips.
    /// </summary>
    public class JobForYouReasonsResult
    {
        /// <summary>Gets or sets the seeker's skills the job asks for (at most 5 counted).</summary>
        public int SkillMatches { get; set; }

        /// <summary>Gets or sets a value indicating whether the job's employment type is in the seeker's preferences.</summary>
        public bool EmploymentType { get; set; }

        /// <summary>Gets or sets a value indicating whether the job's workplace type is in the seeker's preferences.</summary>
        public bool WorkplaceType { get; set; }

        /// <summary>Gets or sets the place (PlaceMatch: 0 none, 1 own parish, 2 own school, 3 own diocese, 4 a place the seeker would work).</summary>
        public int Place { get; set; }

        /// <summary>Gets or sets a value indicating whether the job was posted in the last 7 days.</summary>
        public bool IsNew { get; set; }
    }

    /// <summary>
    /// One row of Jobs for You (usp_JobForYou_Manage 1): the job card and why it is shown. The flat reason columns of the procedure are read into Reasons by the
    /// repository and are not answered themselves.
    /// </summary>
    public class JobForYouCardResult: JobCardResult
    {
        /// <summary>Gets or sets why the job is shown (filled by the repository).</summary>
        public JobForYouReasonsResult Reasons { get; set; } = new();

        /// <summary>Gets or sets the SkillMatches column; only the repository reads it.</summary>
        [JsonIgnore]
        public int SkillMatches { get; set; }

        /// <summary>Gets or sets the EmploymentTypeMatch column; only the repository reads it.</summary>
        [JsonIgnore]
        public bool EmploymentTypeMatch { get; set; }

        /// <summary>Gets or sets the WorkplaceTypeMatch column; only the repository reads it.</summary>
        [JsonIgnore]
        public bool WorkplaceTypeMatch { get; set; }

        /// <summary>Gets or sets the PlaceMatch column; only the repository reads it.</summary>
        [JsonIgnore]
        public int PlaceMatch { get; set; }

        /// <summary>Gets or sets the IsNew column; only the repository reads it.</summary>
        [JsonIgnore]
        public bool IsNew { get; set; }
    }

    /// <summary>
    /// Jobs for You (JobSearchController.GetJobsForYou): whether the seeker has any signal (a skill or a preference) and one page of the ranked jobs.
    /// </summary>
    public class JobsForYouResult
    {
        /// <summary>Gets or sets a value indicating whether the seeker has a skill or a preference (false: the page is empty and invites them to fill them in).</summary>
        public bool HasSignals { get; set; }

        /// <summary>Gets or sets the page, in ranking order.</summary>
        public PagedResult<JobForYouCardResult> Page { get; set; } = new();
    }

    /// <summary>
    /// The filter choices of Find Jobs (JobSearchController.GetJobFilters, usp_JobSearch_Manage 1).
    /// </summary>
    public class JobFiltersResult
    {
        /// <summary>Gets or sets the categories.</summary>
        public List<OptionResult> Categories { get; set; } = [];

        /// <summary>Gets or sets the employment types.</summary>
        public List<OptionResult> EmploymentTypes { get; set; } = [];

        /// <summary>Gets or sets the workplace types.</summary>
        public List<OptionResult> WorkplaceTypes { get; set; } = [];

        /// <summary>Gets or sets the live dioceses that have a job visible to the seeker.</summary>
        public List<OptionResult> Dioceses { get; set; } = [];
    }

    /// <summary>
    /// The employer of the employer page and of the job page (PHASE.md D4-4): the posting unit, its name, about text, website and whether it has a logo.
    /// </summary>
    public class EmployerProfileResult
    {
        /// <summary>Gets or sets the kind of the posting unit (1 diocese, 2 parish, 3 organization).</summary>
        public int UnitKind { get; set; }

        /// <summary>Gets or sets the id of the posting unit.</summary>
        public int UnitId { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the about text, or null.</summary>
        public string? About { get; set; }

        /// <summary>Gets or sets the website, or null.</summary>
        public string? Website { get; set; }

        /// <summary>Gets or sets a value indicating whether the employer has a logo.</summary>
        public bool HasLogo { get; set; }
    }

    /// <summary>
    /// How a job is applied to (the job page, D4-3): the method (1 Job Portal, 2 the employer's website), the résumé and cover-letter modes and the question count.
    /// </summary>
    public class JobApplyInfoResult
    {
        /// <summary>Gets or sets the apply method (1 Job Portal, 2 the employer's website).</summary>
        public int Method { get; set; }

        /// <summary>Gets or sets the résumé mode (1 Required, 2 Optional, 3 Hidden).</summary>
        public int ResumeMode { get; set; }

        /// <summary>Gets or sets the cover letter mode (1 Required, 2 Optional, 3 Hidden).</summary>
        public int CoverLetterMode { get; set; }

        /// <summary>Gets or sets the number of questions of the application form.</summary>
        public int QuestionCount { get; set; }
    }

    /// <summary>
    /// The seeker's own marks on a job (the job page, D4-3).
    /// </summary>
    public class JobMineResult
    {
        /// <summary>Gets or sets a value indicating whether the seeker saved the job.</summary>
        public bool IsSaved { get; set; }

        /// <summary>Gets or sets the seeker's application, or null.</summary>
        public int? ApplicationId { get; set; }

        /// <summary>Gets or sets the status of the seeker's application, or null.</summary>
        public int? ApplicationStatus { get; set; }

        /// <summary>Gets or sets a value indicating whether the seeker opened the employer's link.</summary>
        public bool ExternalClicked { get; set; }

        /// <summary>Gets or sets a value indicating whether the seeker marked "I applied".</summary>
        public bool ExternalApplied { get; set; }
    }

    /// <summary>
    /// The job page (JobSearchController.GetJobDetail, PHASE.md D4-3, usp_JobSearch_Manage 3): the job fields at the top level, the employer, the applicant count,
    /// Similar Jobs, how to apply and the seeker's own marks.
    /// </summary>
    public class JobDetailResult: JobSummaryResult
    {
        /// <summary>Gets or sets the Curia office of a diocese job, or null.</summary>
        public string? CuriaOffice { get; set; }

        /// <summary>Gets or sets the number of openings.</summary>
        public int Openings { get; set; }

        /// <summary>Gets or sets About the Role (sanitised HTML).</summary>
        public string AboutRole { get; set; } = string.Empty;

        /// <summary>Gets or sets the responsibilities (sanitised HTML), or null.</summary>
        public string? Responsibilities { get; set; }

        /// <summary>Gets or sets the required qualifications (sanitised HTML), or null.</summary>
        public string? RequiredQualifications { get; set; }

        /// <summary>Gets or sets the preferred qualifications (sanitised HTML), or null.</summary>
        public string? PreferredQualifications { get; set; }

        /// <summary>Gets or sets the benefits (sanitised HTML), or null.</summary>
        public string? Benefits { get; set; }

        /// <summary>Gets or sets the experience level name, or null.</summary>
        public string? ExperienceLevelName { get; set; }

        /// <summary>Gets or sets the education level name, or null.</summary>
        public string? EducationLevelName { get; set; }

        /// <summary>Gets or sets the start date, or null.</summary>
        public DateTime? StartDate { get; set; }

        /// <summary>Gets or sets the contact name, or null.</summary>
        public string? ContactName { get; set; }

        /// <summary>Gets or sets the contact e-mail, or null.</summary>
        public string? ContactEmail { get; set; }

        /// <summary>Gets or sets the contact phone, or null.</summary>
        public string? ContactPhone { get; set; }

        /// <summary>Gets or sets the title of the job-description file, or null when the job has none.</summary>
        public string? DescriptionFileTitle { get; set; }

        /// <summary>Gets or sets the number of applications that are not withdrawn.</summary>
        public int ApplicantCount { get; set; }

        /// <summary>Gets or sets a value indicating whether the job is shown only to people in chosen groups (phase JP8 D8-12; the groups are never named).</summary>
        public bool LimitedToGroups { get; set; }

        /// <summary>Gets or sets the skills.</summary>
        public List<OptionResult> Skills { get; set; } = [];

        /// <summary>Gets or sets the languages.</summary>
        public List<string> Languages { get; set; } = [];

        /// <summary>Gets or sets the requirements.</summary>
        public List<string> Requirements { get; set; } = [];

        /// <summary>Gets or sets the employer.</summary>
        public EmployerProfileResult Employer { get; set; } = new();

        /// <summary>Gets or sets up to four other visible jobs of the same category, newest first.</summary>
        public List<JobCardResult> SimilarJobs { get; set; } = [];

        /// <summary>Gets or sets how the job is applied to.</summary>
        public JobApplyInfoResult Apply { get; set; } = new();

        /// <summary>Gets or sets the seeker's own marks.</summary>
        public JobMineResult Mine { get; set; } = new();
    }

    /// <summary>
    /// The stored files of a visible job (usp_JobSearch_Manage 6); only the service reads them.
    /// </summary>
    public class JobFilesResult
    {
        /// <summary>Gets or sets the stored cover photo name, or null.</summary>
        public string? CoverFileName { get; set; }

        /// <summary>Gets or sets the stored job-description file name, or null.</summary>
        public string? DescriptionFileName { get; set; }

        /// <summary>Gets or sets the title of the job-description file, or null.</summary>
        public string? DescriptionFileTitle { get; set; }
    }

    /// <summary>
    /// The stored logo of an employer the seeker may see (usp_JobSearch_Manage 7); only the service reads it.
    /// </summary>
    public class EmployerLogoResult
    {
        /// <summary>Gets or sets the stored logo name, or null when the employer has no logo.</summary>
        public string? LogoFileName { get; set; }
    }
}
