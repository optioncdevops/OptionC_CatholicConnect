namespace CatholicConnect.JobPortal.Infrastructure.Models.Output.Profile
{
    /// <summary>
    /// The outcome of a seeker procedure (usp_Profile_Manage 3 to 9, usp_Resume_Manage 1, 2, 3, 6, usp_Preference_Manage 2): a SeekerStatus code, or the new
    /// résumé id, and for a deleted résumé the stored file name the service removes after the commit.
    /// </summary>
    public class SeekerResult
    {
        /// <summary>
        /// Gets or sets the result: a positive id or 1 done, otherwise a SeekerStatus code.
        /// </summary>
        public int Result { get; set; }

        /// <summary>
        /// Gets or sets the stored file name of a deleted résumé, or null.
        /// </summary>
        public string? OldFileName { get; set; }
    }

    /// <summary>
    /// The account a profile belongs to (the first result set of usp_Profile_Manage 1, from JobPortal.fn_AccountCurrent).
    /// </summary>
    public class ProfileAccountResult
    {
        /// <summary>Gets or sets the first name.</summary>
        public string? FirstName { get; set; }

        /// <summary>Gets or sets the last name.</summary>
        public string? LastName { get; set; }

        /// <summary>Gets or sets the e-mail.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the account's diocese, or null.</summary>
        public string? DioceseName { get; set; }

        /// <summary>Gets or sets the name of the account's vicariate (deanery), or null.</summary>
        public string? VicariateName { get; set; }

        /// <summary>Gets or sets the name of the account's parish, or null.</summary>
        public string? ParishName { get; set; }

        /// <summary>Gets or sets the name of the account's organization, or null.</summary>
        public string? OrganizationName { get; set; }

        /// <summary>Gets or sets a value indicating whether the account is adult (18 or over).</summary>
        public bool IsAdult { get; set; }
    }

    /// <summary>
    /// The headline and about text of a profile (the second result set of usp_Profile_Manage 1; no row before the first save).
    /// </summary>
    public class ProfileTextResult
    {
        /// <summary>Gets or sets the headline, or null.</summary>
        public string? Headline { get; set; }

        /// <summary>Gets or sets the about text, or null.</summary>
        public string? About { get; set; }
    }

    /// <summary>
    /// One experience of a profile; the months are "yyyy-MM-01" (the field names of the save body, ExperienceDTO).
    /// </summary>
    public class ExperienceResult
    {
        /// <summary>Gets or sets the job title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the organization.</summary>
        public string Organization { get; set; } = string.Empty;

        /// <summary>Gets or sets the location, or null.</summary>
        public string? Location { get; set; }

        /// <summary>Gets or sets the start month, "yyyy-MM-01".</summary>
        public string StartMonth { get; set; } = string.Empty;

        /// <summary>Gets or sets the end month, "yyyy-MM-01", or null for a current role.</summary>
        public string? EndMonth { get; set; }

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }
    }

    /// <summary>
    /// One education entry of a profile (the field names of the save body, EducationDTO, with the level name).
    /// </summary>
    public class EducationResult
    {
        /// <summary>Gets or sets the school.</summary>
        public string School { get; set; } = string.Empty;

        /// <summary>Gets or sets the qualification, or null.</summary>
        public string? Qualification { get; set; }

        /// <summary>Gets or sets the field of study, or null.</summary>
        public string? Field { get; set; }

        /// <summary>Gets or sets the education level id, or null.</summary>
        public int? EducationLevelId { get; set; }

        /// <summary>Gets or sets the education level name, or null.</summary>
        public string? EducationLevelName { get; set; }

        /// <summary>Gets or sets the start year, or null.</summary>
        public int? StartYear { get; set; }

        /// <summary>Gets or sets the end year, or null.</summary>
        public int? EndYear { get; set; }
    }

    /// <summary>
    /// One certification of a profile; the months are "yyyy-MM-01" (the field names of the save body, CertificationDTO).
    /// </summary>
    public class CertificationResult
    {
        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the issuer, or null.</summary>
        public string? Issuer { get; set; }

        /// <summary>Gets or sets the issue month, or null.</summary>
        public string? IssuedMonth { get; set; }

        /// <summary>Gets or sets the expiry month, or null.</summary>
        public string? ExpiresMonth { get; set; }

        /// <summary>Gets or sets the https link, or null.</summary>
        public string? Link { get; set; }

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }
    }

    /// <summary>
    /// One language of a profile, with the level name.
    /// </summary>
    public class LanguageResult
    {
        /// <summary>Gets or sets the language name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the level id.</summary>
        public int LevelId { get; set; }

        /// <summary>Gets or sets the level name.</summary>
        public string LevelName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One Verified badge the account has now (JobPortal.fn_AccountBadge), with the seeker's choice (hidden when never chosen).
    /// </summary>
    public class BadgeResult
    {
        /// <summary>Gets or sets the badge kind (ProfileBadgeKind).</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets the source id (sent back by SaveBadges).</summary>
        public int SourceId { get; set; }

        /// <summary>Gets or sets the label ("Parishioner of St. Mary", ...).</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether posters may see the badge.</summary>
        public bool IsShown { get; set; }
    }

    /// <summary>
    /// One completeness item of a profile as the procedure reports it (the last result set of usp_Profile_Manage 1, D3-6).
    /// </summary>
    public class CompletenessItemResult
    {
        /// <summary>Gets or sets the item code (headline, about, experience, education, skills, languages, resume, preferences).</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the item is done.</summary>
        public bool IsDone { get; set; }
    }

    /// <summary>
    /// The completeness of a profile (D3-6): the percent of the items done and the codes of the items missing, in order.
    /// </summary>
    public class ProfileCompletenessResult
    {
        /// <summary>Gets or sets the percent done, 0 to 100 (rounded down).</summary>
        public int Percent { get; set; }

        /// <summary>Gets or sets the codes of the items missing.</summary>
        public List<string> Missing { get; set; } = [];
    }

    /// <summary>
    /// My Profile (ProfileController.GetMyProfile, PHASE.md JP3 section 3): every section, the badges, the completeness and the account.
    /// </summary>
    public class ProfileResult
    {
        /// <summary>Gets or sets the headline, or null.</summary>
        public string? Headline { get; set; }

        /// <summary>Gets or sets the about text, or null.</summary>
        public string? About { get; set; }

        /// <summary>Gets or sets the experiences in the seeker's order.</summary>
        public List<ExperienceResult> Experiences { get; set; } = [];

        /// <summary>Gets or sets the education entries in the seeker's order.</summary>
        public List<EducationResult> Education { get; set; } = [];

        /// <summary>Gets or sets the certifications in the seeker's order.</summary>
        public List<CertificationResult> Certifications { get; set; } = [];

        /// <summary>Gets or sets the skills in the seeker's order (a skill made inactive since stays, IsActive false).</summary>
        public List<JobSkillResult> Skills { get; set; } = [];

        /// <summary>Gets or sets the languages in the seeker's order.</summary>
        public List<LanguageResult> Languages { get; set; } = [];

        /// <summary>Gets or sets the Verified badges the account has now.</summary>
        public List<BadgeResult> Badges { get; set; } = [];

        /// <summary>Gets or sets the completeness, computed by the service from CompletenessItems.</summary>
        public ProfileCompletenessResult Completeness { get; set; } = new();

        /// <summary>Gets or sets the completeness items as the procedure reported them (not sent to the client).</summary>
        [JsonIgnore]
        public List<CompletenessItemResult> CompletenessItems { get; set; } = [];

        /// <summary>Gets or sets the account, or null when the account is not a current Job Seeker.</summary>
        public ProfileAccountResult? Account { get; set; }
    }

    /// <summary>
    /// The options of the profile forms (ProfileController.GetProfileOptions).
    /// </summary>
    public class ProfileOptionsResult
    {
        /// <summary>Gets or sets the active skills by name.</summary>
        public List<OptionResult> Skills { get; set; } = [];

        /// <summary>Gets or sets the education levels.</summary>
        public List<OptionResult> EducationLevels { get; set; } = [];

        /// <summary>Gets or sets the language levels.</summary>
        public List<OptionResult> LanguageLevels { get; set; } = [];
    }
}
