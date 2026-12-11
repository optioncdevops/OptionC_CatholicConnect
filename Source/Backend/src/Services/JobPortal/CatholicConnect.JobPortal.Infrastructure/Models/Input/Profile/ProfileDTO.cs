namespace CatholicConnect.JobPortal.Infrastructure.Models.Input.Profile
{
    /// <summary>
    /// Input DTO of ProfileController.SaveProfileSummary (phase JP3, D3-4): the headline and the about text, plain text. Empty text clears the field.
    /// </summary>
    public class ProfileSummaryDTO
    {
        /// <summary>
        /// Gets or sets the headline (up to ProfileLimits.HeadlineMaxLength), or null.
        /// </summary>
        public string? Headline { get; set; }

        /// <summary>
        /// Gets or sets the about text (up to ProfileLimits.TextMaxLength), or null.
        /// </summary>
        public string? About { get; set; }
    }

    /// <summary>
    /// One experience of My Profile (D3-5). Serialised into the @Items JSON with these property names (usp_Profile_Manage 4 reads $.Title, $.Organization,
    /// $.Location, $.StartMonth, $.EndMonth, $.Description).
    /// </summary>
    public class ExperienceDTO
    {
        /// <summary>
        /// Gets or sets the job title (1 to ProfileLimits.NameMaxLength).
        /// </summary>
        public string? Title { get; set; }

        /// <summary>
        /// Gets or sets the organization (1 to ProfileLimits.NameMaxLength).
        /// </summary>
        public string? Organization { get; set; }

        /// <summary>
        /// Gets or sets the location (up to ProfileLimits.NameMaxLength), or null.
        /// </summary>
        public string? Location { get; set; }

        /// <summary>
        /// Gets or sets the start month (the first day of the month, "yyyy-MM-01").
        /// </summary>
        public DateTime? StartMonth { get; set; }

        /// <summary>
        /// Gets or sets the end month (the first day of the month, not before the start month), or null for a current role.
        /// </summary>
        public DateTime? EndMonth { get; set; }

        /// <summary>
        /// Gets or sets the description (up to ProfileLimits.TextMaxLength), or null.
        /// </summary>
        public string? Description { get; set; }
    }

    /// <summary>
    /// Input DTO of ProfileController.SaveExperiences: the whole list, which replaces the stored one (an empty list clears the section).
    /// </summary>
    public class ExperiencesDTO
    {
        /// <summary>
        /// Gets or sets the experiences in the seeker's order. Nullable so that a body without the list reaches the validator and answers its catalog message.
        /// </summary>
        public List<ExperienceDTO>? Items { get; set; } = [];

        /// <summary>
        /// Writes the experiences as the @Items JSON array the procedure reads (System.Text.Json, the property names of ExperienceDTO).
        /// </summary>
        /// <returns>The JSON array.</returns>
        public string ToSqlJson()
        {
            return JsonSerializer.Serialize(Items ?? []);
        }
    }

    /// <summary>
    /// One education entry of My Profile (D3-5). Serialised into the @Items JSON with these property names (usp_Profile_Manage 5).
    /// </summary>
    public class EducationDTO
    {
        /// <summary>
        /// Gets or sets the school (1 to ProfileLimits.NameMaxLength).
        /// </summary>
        public string? School { get; set; }

        /// <summary>
        /// Gets or sets the qualification (up to ProfileLimits.NameMaxLength), or null.
        /// </summary>
        public string? Qualification { get; set; }

        /// <summary>
        /// Gets or sets the field of study (up to ProfileLimits.NameMaxLength), or null.
        /// </summary>
        public string? Field { get; set; }

        /// <summary>
        /// Gets or sets the education level (JobPortal.EducationLevel), or null.
        /// </summary>
        public int? EducationLevelId { get; set; }

        /// <summary>
        /// Gets or sets the start year (ProfileLimits.YearMin to this year + ProfileLimits.YearsAhead), or null.
        /// </summary>
        public int? StartYear { get; set; }

        /// <summary>
        /// Gets or sets the end year (same range, not before the start year), or null.
        /// </summary>
        public int? EndYear { get; set; }
    }

    /// <summary>
    /// Input DTO of ProfileController.SaveEducation: the whole list, which replaces the stored one.
    /// </summary>
    public class EducationListDTO
    {
        /// <summary>
        /// Gets or sets the education entries in the seeker's order.
        /// </summary>
        public List<EducationDTO>? Items { get; set; } = [];

        /// <summary>
        /// Writes the entries as the @Items JSON array the procedure reads (the property names of EducationDTO).
        /// </summary>
        /// <returns>The JSON array.</returns>
        public string ToSqlJson()
        {
            return JsonSerializer.Serialize(Items ?? []);
        }
    }

    /// <summary>
    /// One certification of My Profile (D3-5). Serialised into the @Items JSON with these property names (usp_Profile_Manage 6).
    /// </summary>
    public class CertificationDTO
    {
        /// <summary>
        /// Gets or sets the name (1 to ProfileLimits.NameMaxLength).
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// Gets or sets the issuer (up to ProfileLimits.NameMaxLength), or null.
        /// </summary>
        public string? Issuer { get; set; }

        /// <summary>
        /// Gets or sets the issue month (the first day of the month), or null.
        /// </summary>
        public DateTime? IssuedMonth { get; set; }

        /// <summary>
        /// Gets or sets the expiry month (the first day of the month, not before the issue month), or null.
        /// </summary>
        public DateTime? ExpiresMonth { get; set; }

        /// <summary>
        /// Gets or sets the https link (up to ProfileLimits.LinkMaxLength), or null.
        /// </summary>
        public string? Link { get; set; }

        /// <summary>
        /// Gets or sets the description (up to ProfileLimits.TextMaxLength), or null.
        /// </summary>
        public string? Description { get; set; }
    }

    /// <summary>
    /// Input DTO of ProfileController.SaveCertifications: the whole list, which replaces the stored one.
    /// </summary>
    public class CertificationsDTO
    {
        /// <summary>
        /// Gets or sets the certifications in the seeker's order.
        /// </summary>
        public List<CertificationDTO>? Items { get; set; } = [];

        /// <summary>
        /// Writes the certifications as the @Items JSON array the procedure reads (the property names of CertificationDTO).
        /// </summary>
        /// <returns>The JSON array.</returns>
        public string ToSqlJson()
        {
            return JsonSerializer.Serialize(Items ?? []);
        }
    }

    /// <summary>
    /// Input DTO of ProfileController.SaveSkills: the skill ids of the fixed list in the seeker's order, which replace the stored ones.
    /// </summary>
    public class ProfileSkillsDTO
    {
        /// <summary>
        /// Gets or sets the skill ids (JobPortal.Skill), each once.
        /// </summary>
        public List<int>? SkillIds { get; set; } = [];

        /// <summary>
        /// Writes the ids as the @SkillIds JSON array the procedure reads.
        /// </summary>
        /// <returns>The JSON array.</returns>
        public string ToSqlJson()
        {
            return JsonSerializer.Serialize(SkillIds ?? []);
        }
    }

    /// <summary>
    /// One language of My Profile (D3-5). Serialised into the @Items JSON with these property names (usp_Profile_Manage 8 reads $.Name, $.LevelId).
    /// </summary>
    public class LanguageDTO
    {
        /// <summary>
        /// Gets or sets the language name (1 to ProfileLimits.LanguageMaxLength), unique in the list.
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// Gets or sets the level (JobPortal.LanguageLevel: 1 Basic, 2 Conversational, 3 Fluent, 4 Native).
        /// </summary>
        public int LevelId { get; set; }
    }

    /// <summary>
    /// Input DTO of ProfileController.SaveLanguages: the whole list, which replaces the stored one.
    /// </summary>
    public class LanguagesDTO
    {
        /// <summary>
        /// Gets or sets the languages in the seeker's order.
        /// </summary>
        public List<LanguageDTO>? Items { get; set; } = [];

        /// <summary>
        /// Writes the languages as the @Items JSON array the procedure reads (the property names of LanguageDTO).
        /// </summary>
        /// <returns>The JSON array.</returns>
        public string ToSqlJson()
        {
            return JsonSerializer.Serialize(Items ?? []);
        }
    }

    /// <summary>
    /// The seeker's choice for one Verified badge (D3-3). Serialised into the @Items JSON with these property names (usp_Profile_Manage 9 reads $.Kind,
    /// $.SourceId, $.IsShown).
    /// </summary>
    public class BadgeChoiceDTO
    {
        /// <summary>
        /// Gets or sets the badge kind (ProfileBadgeKind 1 to 7).
        /// </summary>
        public int Kind { get; set; }

        /// <summary>
        /// Gets or sets the source id of the badge, as GetMyProfile returned it.
        /// </summary>
        public int SourceId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether posters may see the badge.
        /// </summary>
        public bool IsShown { get; set; }
    }

    /// <summary>
    /// Input DTO of ProfileController.SaveBadges: the choices, which replace the stored ones. Only badges the account has now are accepted.
    /// </summary>
    public class BadgesDTO
    {
        /// <summary>
        /// Gets or sets the badge choices.
        /// </summary>
        public List<BadgeChoiceDTO>? Items { get; set; } = [];

        /// <summary>
        /// Writes the choices as the @Items JSON array the procedure reads (the property names of BadgeChoiceDTO).
        /// </summary>
        /// <returns>The JSON array.</returns>
        public string ToSqlJson()
        {
            return JsonSerializer.Serialize(Items ?? []);
        }
    }
}
