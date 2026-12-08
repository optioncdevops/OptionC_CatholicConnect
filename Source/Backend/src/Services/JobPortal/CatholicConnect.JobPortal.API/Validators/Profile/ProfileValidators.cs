namespace CatholicConnect.JobPortal.API.Validators.Profile
{
    /// <summary>
    /// FluentValidation validator for ProfileSummaryDTO (Summary of My Profile, PHASE.md D3-4): a headline of at most ProfileLimits.HeadlineMaxLength and an about
    /// text of at most ProfileLimits.TextMaxLength characters, both optional plain text.
    /// </summary>
    public class ProfileSummaryDTOValidator: AbstractValidator<ProfileSummaryDTO>
    {
        /// <summary>
        /// Declares the rules of the summary.
        /// </summary>
        public ProfileSummaryDTOValidator()
        {
            RuleFor(input => input.Headline).MaximumLength(ProfileLimits.HeadlineMaxLength).WithMessage(JobPortalMessages.HeadlineTooLong);
            RuleFor(input => input.About).MaximumLength(ProfileLimits.TextMaxLength).WithMessage(JobPortalMessages.ProfileAboutTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for one ExperienceDTO (D3-5): a title and an organization of 1 to ProfileLimits.NameMaxLength characters, a location of at most that,
    /// a start month that is the first day of a month, an end month that is the first day of a month and not before the start (empty = current), a description
    /// of at most ProfileLimits.TextMaxLength characters.
    /// </summary>
    public class ExperienceDTOValidator: AbstractValidator<ExperienceDTO>
    {
        /// <summary>
        /// Declares the rules of one experience.
        /// </summary>
        public ExperienceDTOValidator()
        {
            RuleFor(item => item.Title).Must(title => !string.IsNullOrWhiteSpace(title)).WithMessage(JobPortalMessages.ExperienceTitleRequired);
            RuleFor(item => item.Title).Must(title => title!.Trim().Length <= ProfileLimits.NameMaxLength).WithMessage(JobPortalMessages.ExperienceTitleTooLong).When(item => !string.IsNullOrWhiteSpace(item.Title));
            RuleFor(item => item.Organization).Must(organization => !string.IsNullOrWhiteSpace(organization)).WithMessage(JobPortalMessages.ExperienceOrganizationRequired);
            RuleFor(item => item.Organization).Must(organization => organization!.Trim().Length <= ProfileLimits.NameMaxLength).WithMessage(JobPortalMessages.ExperienceOrganizationTooLong).When(item => !string.IsNullOrWhiteSpace(item.Organization));
            RuleFor(item => item.Location).MaximumLength(ProfileLimits.NameMaxLength).WithMessage(JobPortalMessages.ExperienceLocationTooLong);
            RuleFor(item => item.StartMonth).NotNull().WithMessage(JobPortalMessages.ExperienceStartRequired);
            RuleFor(item => item.StartMonth).Must(month => month!.Value.Day == 1 && month.Value.TimeOfDay == TimeSpan.Zero).WithMessage(JobPortalMessages.MonthInvalid).When(item => item.StartMonth.HasValue);
            RuleFor(item => item.EndMonth).Must(month => month!.Value.Day == 1 && month.Value.TimeOfDay == TimeSpan.Zero).WithMessage(JobPortalMessages.MonthInvalid).When(item => item.EndMonth.HasValue);
            RuleFor(item => item.EndMonth).Must((item, endMonth) => endMonth >= item.StartMonth).WithMessage(JobPortalMessages.ExperienceEndBeforeStart).When(item => item.StartMonth.HasValue && item.EndMonth.HasValue);
            RuleFor(item => item.Description).MaximumLength(ProfileLimits.TextMaxLength).WithMessage(JobPortalMessages.DescriptionTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for ExperiencesDTO (Experience of My Profile): a list that is sent, of at most ProfileLimits.ExperiencesMax entries, each filled
    /// in and valid (ExperienceDTOValidator). An empty list clears the section. JobPortal.usp_Profile_Manage ActionId 4 checks the limits again.
    /// </summary>
    public class ExperiencesDTOValidator: AbstractValidator<ExperiencesDTO>
    {
        /// <summary>
        /// Declares the rules of the experience list.
        /// </summary>
        public ExperiencesDTOValidator()
        {
            RuleFor(input => input.Items).NotNull().WithMessage(JobPortalMessages.ProfileItemsRequired);
            RuleFor(input => input.Items).Must(items => items!.Count <= ProfileLimits.ExperiencesMax).WithMessage(JobPortalMessages.ExperiencesTooMany).When(input => input.Items is not null);
            RuleForEach(input => input.Items).NotNull().WithMessage(JobPortalMessages.ProfileItemInvalid).SetValidator(new ExperienceDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for one EducationDTO (D3-5): a school of 1 to ProfileLimits.NameMaxLength characters, a qualification and a field of at most that,
    /// an education level id of 1 to ProfileLimits.EducationLevelIdMax when sent, years of ProfileLimits.YearMin to this year + ProfileLimits.YearsAhead when sent,
    /// and an end year not before the start year.
    /// </summary>
    public class EducationDTOValidator: AbstractValidator<EducationDTO>
    {
        /// <summary>
        /// Declares the rules of one education entry.
        /// </summary>
        public EducationDTOValidator()
        {
            RuleFor(item => item.School).Must(school => !string.IsNullOrWhiteSpace(school)).WithMessage(JobPortalMessages.SchoolRequired);
            RuleFor(item => item.School).Must(school => school!.Trim().Length <= ProfileLimits.NameMaxLength).WithMessage(JobPortalMessages.SchoolTooLong).When(item => !string.IsNullOrWhiteSpace(item.School));
            RuleFor(item => item.Qualification).MaximumLength(ProfileLimits.NameMaxLength).WithMessage(JobPortalMessages.QualificationTooLong);
            RuleFor(item => item.Field).MaximumLength(ProfileLimits.NameMaxLength).WithMessage(JobPortalMessages.FieldTooLong);
            RuleFor(item => item.EducationLevelId).InclusiveBetween((int)DefaultNumber.One, ProfileLimits.EducationLevelIdMax).WithMessage(JobPortalMessages.EducationLevelInvalid).When(item => item.EducationLevelId.HasValue);
            RuleFor(item => item.StartYear).Must(year => year >= ProfileLimits.YearMin && year <= DateTime.UtcNow.Year + ProfileLimits.YearsAhead).WithMessage(JobPortalMessages.YearInvalid).When(item => item.StartYear.HasValue);
            RuleFor(item => item.EndYear).Must(year => year >= ProfileLimits.YearMin && year <= DateTime.UtcNow.Year + ProfileLimits.YearsAhead).WithMessage(JobPortalMessages.YearInvalid).When(item => item.EndYear.HasValue);
            RuleFor(item => item.EndYear).Must((item, endYear) => endYear >= item.StartYear).WithMessage(JobPortalMessages.EndYearBeforeStart).When(item => item.StartYear.HasValue && item.EndYear.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for EducationListDTO (Education of My Profile): a list that is sent, of at most ProfileLimits.EducationMax entries, each filled in
    /// and valid (EducationDTOValidator). Whether an education level exists is the procedure's rule (usp_Profile_Manage ActionId 5).
    /// </summary>
    public class EducationListDTOValidator: AbstractValidator<EducationListDTO>
    {
        /// <summary>
        /// Declares the rules of the education list.
        /// </summary>
        public EducationListDTOValidator()
        {
            RuleFor(input => input.Items).NotNull().WithMessage(JobPortalMessages.ProfileItemsRequired);
            RuleFor(input => input.Items).Must(items => items!.Count <= ProfileLimits.EducationMax).WithMessage(JobPortalMessages.EducationTooMany).When(input => input.Items is not null);
            RuleForEach(input => input.Items).NotNull().WithMessage(JobPortalMessages.ProfileItemInvalid).SetValidator(new EducationDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for one CertificationDTO (D3-5): a name of 1 to ProfileLimits.NameMaxLength characters, an issuer of at most that, months that are
    /// the first day of a month, an expiry not before the issue month, an https link of at most ProfileLimits.LinkMaxLength characters when sent, and a description
    /// of at most ProfileLimits.TextMaxLength characters.
    /// </summary>
    public class CertificationDTOValidator: AbstractValidator<CertificationDTO>
    {
        /// <summary>
        /// Declares the rules of one certification.
        /// </summary>
        public CertificationDTOValidator()
        {
            RuleFor(item => item.Name).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(JobPortalMessages.CertificationNameRequired);
            RuleFor(item => item.Name).Must(name => name!.Trim().Length <= ProfileLimits.NameMaxLength).WithMessage(JobPortalMessages.CertificationNameTooLong).When(item => !string.IsNullOrWhiteSpace(item.Name));
            RuleFor(item => item.Issuer).MaximumLength(ProfileLimits.NameMaxLength).WithMessage(JobPortalMessages.IssuerTooLong);
            RuleFor(item => item.IssuedMonth).Must(month => month!.Value.Day == 1 && month.Value.TimeOfDay == TimeSpan.Zero).WithMessage(JobPortalMessages.MonthInvalid).When(item => item.IssuedMonth.HasValue);
            RuleFor(item => item.ExpiresMonth).Must(month => month!.Value.Day == 1 && month.Value.TimeOfDay == TimeSpan.Zero).WithMessage(JobPortalMessages.MonthInvalid).When(item => item.ExpiresMonth.HasValue);
            RuleFor(item => item.ExpiresMonth).Must((item, expiresMonth) => expiresMonth >= item.IssuedMonth).WithMessage(JobPortalMessages.ExpiresBeforeIssued).When(item => item.IssuedMonth.HasValue && item.ExpiresMonth.HasValue);
            RuleFor(item => item.Link).Must(link => link!.Trim().Length <= ProfileLimits.LinkMaxLength && Uri.TryCreate(link.Trim(), UriKind.Absolute, out var uri) && uri.Scheme == ProfileLimits.LinkScheme).WithMessage(JobPortalMessages.CertificationLinkInvalid).When(item => !string.IsNullOrWhiteSpace(item.Link));
            RuleFor(item => item.Description).MaximumLength(ProfileLimits.TextMaxLength).WithMessage(JobPortalMessages.DescriptionTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for CertificationsDTO (Certifications of My Profile): a list that is sent, of at most ProfileLimits.CertificationsMax entries, each
    /// filled in and valid (CertificationDTOValidator).
    /// </summary>
    public class CertificationsDTOValidator: AbstractValidator<CertificationsDTO>
    {
        /// <summary>
        /// Declares the rules of the certification list.
        /// </summary>
        public CertificationsDTOValidator()
        {
            RuleFor(input => input.Items).NotNull().WithMessage(JobPortalMessages.ProfileItemsRequired);
            RuleFor(input => input.Items).Must(items => items!.Count <= ProfileLimits.CertificationsMax).WithMessage(JobPortalMessages.CertificationsTooMany).When(input => input.Items is not null);
            RuleForEach(input => input.Items).NotNull().WithMessage(JobPortalMessages.ProfileItemInvalid).SetValidator(new CertificationDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for ProfileSkillsDTO (Skills of My Profile): an id list that is sent, of at most ProfileLimits.SkillsMax ids above 0, each once.
    /// Whether a skill exists (and is active, unless the profile kept it) is the procedure's rule (usp_Profile_Manage ActionId 7).
    /// </summary>
    public class ProfileSkillsDTOValidator: AbstractValidator<ProfileSkillsDTO>
    {
        /// <summary>
        /// Declares the rules of the skills.
        /// </summary>
        public ProfileSkillsDTOValidator()
        {
            RuleFor(input => input.SkillIds).NotNull().WithMessage(JobPortalMessages.SkillIdsRequired);
            RuleFor(input => input.SkillIds).Must(skillIds => skillIds!.Count <= ProfileLimits.SkillsMax).WithMessage(JobPortalMessages.SkillsTooMany).When(input => input.SkillIds is not null);
            RuleFor(input => input.SkillIds).Must(skillIds => skillIds!.All(skillId => skillId > 0) && skillIds!.Distinct().Count() == skillIds!.Count).WithMessage(JobPortalMessages.ProfileSkillInvalid).When(input => input.SkillIds is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for one LanguageDTO (D3-5): a name of 1 to ProfileLimits.LanguageMaxLength characters and a level of 1 to
    /// ProfileLimits.LanguageLevelMax (LanguageLevel).
    /// </summary>
    public class LanguageDTOValidator: AbstractValidator<LanguageDTO>
    {
        /// <summary>
        /// Declares the rules of one language.
        /// </summary>
        public LanguageDTOValidator()
        {
            RuleFor(item => item.Name).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(JobPortalMessages.LanguageNameRequired);
            RuleFor(item => item.Name).Must(name => name!.Trim().Length <= ProfileLimits.LanguageMaxLength).WithMessage(JobPortalMessages.LanguageNameTooLong).When(item => !string.IsNullOrWhiteSpace(item.Name));
            RuleFor(item => item.LevelId).InclusiveBetween((int)DefaultNumber.One, ProfileLimits.LanguageLevelMax).WithMessage(JobPortalMessages.LanguageLevelInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for LanguagesDTO (Languages of My Profile): a list that is sent, of at most ProfileLimits.LanguagesMax entries, each filled in and
    /// valid (LanguageDTOValidator), each language once (trimmed, case ignored).
    /// </summary>
    public class LanguagesDTOValidator: AbstractValidator<LanguagesDTO>
    {
        /// <summary>
        /// Declares the rules of the language list.
        /// </summary>
        public LanguagesDTOValidator()
        {
            RuleFor(input => input.Items).NotNull().WithMessage(JobPortalMessages.ProfileItemsRequired);
            RuleFor(input => input.Items).Must(items => items!.Count <= ProfileLimits.LanguagesMax).WithMessage(JobPortalMessages.LanguagesTooMany).When(input => input.Items is not null);
            RuleForEach(input => input.Items).NotNull().WithMessage(JobPortalMessages.ProfileItemInvalid).SetValidator(new LanguageDTOValidator());
            RuleFor(input => input.Items).Must(items => items!.Where(item => !string.IsNullOrWhiteSpace(item?.Name)).Select(item => item!.Name!.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == items!.Count(item => !string.IsNullOrWhiteSpace(item?.Name))).WithMessage(JobPortalMessages.LanguagesNotUnique).When(input => input.Items is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for BadgesDTO (Verified Badges of My Profile, D3-3): a list that is sent, of at most ProfileLimits.BadgesMax choices, each filled
    /// in with a kind of 1 to 7 (ProfileBadgeKind) and a source id above 0, each badge once. Whether the account has the badge now is the procedure's rule
    /// (usp_Profile_Manage ActionId 9 answers LookupInvalid).
    /// </summary>
    public class BadgesDTOValidator: AbstractValidator<BadgesDTO>
    {
        /// <summary>
        /// Declares the rules of the badge choices.
        /// </summary>
        public BadgesDTOValidator()
        {
            RuleFor(input => input.Items).NotNull().WithMessage(JobPortalMessages.ProfileItemsRequired);
            RuleFor(input => input.Items).Must(items => items!.Count <= ProfileLimits.BadgesMax && items.TrueForAll(item => item is not null && item.Kind >= (int)ProfileBadgeKind.Parishioner && item.Kind <= (int)ProfileBadgeKind.Organization && item.SourceId > 0) && items.DistinctBy(item => (item!.Kind, item.SourceId)).Count() == items.Count).WithMessage(JobPortalMessages.BadgesInvalid).When(input => input.Items is not null);
        }
    }
}
