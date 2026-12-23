namespace CatholicConnect.JobPortal.API.Validators.Job
{
    /// <summary>
    /// FluentValidation validator for JobDTO (Add Job, README section 3.2): the hiring unit, title, category, employment type, openings, the rich text parts, the levels,
    /// workplace, location, salary, closing date, contact, how to apply, the form modes and the lists. Whether the hiring unit is the poster's own or one it sponsors,
    /// whether a lookup id still exists and whether the job's state allows the change are the procedure's rules (JobPortal.usp_Job_Manage).
    /// </summary>
    public class JobDTOValidator: AbstractValidator<JobDTO>
    {
        /// <summary>
        /// Declares the rules of the job form.
        /// </summary>
        public JobDTOValidator()
        {
            RuleFor(input => input.HiringKind).InclusiveBetween((int)HiringKind.Diocese, (int)HiringKind.Organization).WithMessage(JobPortalMessages.HiringUnitRequired);
            RuleFor(input => input.HiringId).GreaterThan(0).WithMessage(JobPortalMessages.HiringUnitRequired);
            RuleFor(input => input.Title).Must(title => title is not null && title.Trim().Length is > 0 and <= JobLimits.TitleMaxLength).WithMessage(JobPortalMessages.TitleRequired);
            RuleFor(input => input.CuriaOffice).MaximumLength(JobLimits.CuriaOfficeMaxLength).WithMessage(JobPortalMessages.CuriaOfficeTooLong);
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(JobPortalMessages.CategoryRequired);
            RuleFor(input => input.EmploymentTypeId).InclusiveBetween(1, byte.MaxValue).WithMessage(JobPortalMessages.EmploymentTypeRequired);
            RuleFor(input => input.Openings).InclusiveBetween(1, JobLimits.OpeningsMax).WithMessage(JobPortalMessages.OpeningsInvalid);
            RuleFor(input => input.AboutRole).Cascade(CascadeMode.Stop).Must(ConversionHelper.RichTextHasText).WithMessage(JobPortalMessages.AboutRoleRequired).MaximumLength(JobLimits.RichTextMaxLength).WithMessage(JobPortalMessages.RichTextTooLong);
            RuleFor(input => input.Responsibilities).MaximumLength(JobLimits.RichTextMaxLength).WithMessage(JobPortalMessages.RichTextTooLong);
            RuleFor(input => input.RequiredQualifications).MaximumLength(JobLimits.RichTextMaxLength).WithMessage(JobPortalMessages.RichTextTooLong);
            RuleFor(input => input.PreferredQualifications).MaximumLength(JobLimits.RichTextMaxLength).WithMessage(JobPortalMessages.RichTextTooLong);
            RuleFor(input => input.Benefits).MaximumLength(JobLimits.RichTextMaxLength).WithMessage(JobPortalMessages.RichTextTooLong);
            RuleFor(input => input.ExperienceLevelId).InclusiveBetween(1, byte.MaxValue).WithMessage(JobPortalMessages.LevelInvalid).When(input => input.ExperienceLevelId.HasValue);
            RuleFor(input => input.EducationLevelId).InclusiveBetween(1, byte.MaxValue).WithMessage(JobPortalMessages.LevelInvalid).When(input => input.EducationLevelId.HasValue);
            RuleFor(input => input.WorkplaceTypeId).InclusiveBetween(1, byte.MaxValue).WithMessage(JobPortalMessages.WorkplaceTypeRequired);
            RuleFor(input => input.Location).Must(location => location is not null && location.Trim().Length is > 0 and <= JobLimits.LocationMaxLength).WithMessage(JobPortalMessages.LocationRequired);
            RuleFor(input => input.SalaryFrom).InclusiveBetween(0, JobLimits.SalaryMax).WithMessage(JobPortalMessages.SalaryInvalid).When(input => input.SalaryFrom.HasValue);
            RuleFor(input => input.SalaryTo).InclusiveBetween(0, JobLimits.SalaryMax).WithMessage(JobPortalMessages.SalaryInvalid).When(input => input.SalaryTo.HasValue);
            RuleFor(input => input.SalaryTo).Must((input, salaryTo) => salaryTo >= input.SalaryFrom).WithMessage(JobPortalMessages.SalaryRangeInvalid).When(input => input.SalaryFrom.HasValue && input.SalaryTo.HasValue);
            RuleFor(input => input.CurrencyCode).Matches(JobLimits.CurrencyPattern).WithMessage(JobPortalMessages.CurrencyInvalid).When(input => !string.IsNullOrWhiteSpace(input.CurrencyCode));
            RuleFor(input => input.SalaryPer).Must(per => per is >= 1 and <= JobLimits.SalaryPerMax).WithMessage(JobPortalMessages.SalaryPerRequired).When(input => input.SalaryFrom.HasValue || input.SalaryTo.HasValue || input.SalaryPer.HasValue);
            RuleFor(input => input.ClosingDate).Must(date => date.HasValue && date.Value.Date >= ConversionHelper.EarliestCalendarDate(DateTime.UtcNow, JobLimits.EarliestUtcOffsetHours)).WithMessage(JobPortalMessages.ClosingDateRequired);
            RuleFor(input => input.ContactName).MaximumLength(JobLimits.ContactNameMaxLength).WithMessage(JobPortalMessages.ContactNameTooLong);
            RuleFor(input => input.ContactEmail).Cascade(CascadeMode.Stop).MaximumLength(JobLimits.ContactEmailMaxLength).WithMessage(JobPortalMessages.ContactEmailInvalid).EmailAddress().WithMessage(JobPortalMessages.ContactEmailInvalid).When(input => !string.IsNullOrWhiteSpace(input.ContactEmail));
            RuleFor(input => input.ContactPhone).Cascade(CascadeMode.Stop).MaximumLength(JobLimits.ContactPhoneMaxLength).WithMessage(JobPortalMessages.ContactPhoneInvalid).Matches(JobLimits.ContactPhonePattern).WithMessage(JobPortalMessages.ContactPhoneInvalid).When(input => !string.IsNullOrWhiteSpace(input.ContactPhone));
            RuleFor(input => input.ApplyMethod).InclusiveBetween((int)ApplyMethod.JobPortal, (int)ApplyMethod.ExternalLink).WithMessage(JobPortalMessages.ApplyMethodInvalid);
            RuleFor(input => input.ApplyUrl).Must(url => url is not null && url.Trim().Length <= JobLimits.ApplyUrlMaxLength && Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps).WithMessage(JobPortalMessages.ApplyUrlInvalid).When(input => input.ApplyMethod == (int)ApplyMethod.ExternalLink || !string.IsNullOrWhiteSpace(input.ApplyUrl));
            RuleFor(input => input.ResumeMode).InclusiveBetween(1, JobLimits.FieldModeMax).WithMessage(JobPortalMessages.FormModeInvalid);
            RuleFor(input => input.CoverLetterMode).InclusiveBetween(1, JobLimits.FieldModeMax).WithMessage(JobPortalMessages.FormModeInvalid);
            RuleFor(input => input.SkillIds).Must(skillIds => skillIds is not null && skillIds.Count <= JobLimits.SkillsMax && skillIds.All(skillId => skillId > 0) && skillIds.Distinct().Count() == skillIds.Count).WithMessage(JobPortalMessages.SkillsInvalid);
            RuleFor(input => input.Languages).Must(languages => languages is not null && languages.Count <= JobLimits.LanguagesMax && languages.All(language => language is not null && language.Trim().Length is > 0 and <= JobLimits.LanguageMaxLength) && languages.Select(language => language.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == languages.Count).WithMessage(JobPortalMessages.LanguagesInvalid);
            RuleFor(input => input.Requirements).Must(requirements => requirements is not null && requirements.Count <= JobLimits.RequirementsMax && requirements.All(requirement => requirement is not null && requirement.Trim().Length is > 0 and <= JobLimits.RequirementMaxLength)).WithMessage(JobPortalMessages.RequirementsInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for JobUpdateDTO (Edit Job): the rules of JobDTOValidator and a job id above 0.
    /// </summary>
    public class JobUpdateDTOValidator: AbstractValidator<JobUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public JobUpdateDTOValidator()
        {
            Include(new JobDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(JobPortalMessages.JobIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for JobQueryDTO (My Jobs): the shared paging, search and sort rules (PagedQueryDTOValidator), a sort column of
    /// JobLimits.SortColumns, a state filter of 1 to 4 when sent, and a time zone offset within JobLimits.UtcOffsetMinutesMax.
    /// </summary>
    public class JobQueryDTOValidator: AbstractValidator<JobQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public JobQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => JobLimits.SortColumns.Contains(sortBy, StringComparer.OrdinalIgnoreCase)).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrWhiteSpace(input.SortBy));
            RuleFor(input => input.State).InclusiveBetween((int)JobState.Draft, JobLimits.StateMax).WithMessage(JobPortalMessages.StateInvalid).When(input => input.State.HasValue);
            RuleFor(input => input.UtcOffsetMinutes).InclusiveBetween(-JobLimits.UtcOffsetMinutesMax, JobLimits.UtcOffsetMinutesMax).WithMessage(JobPortalMessages.UtcOffsetInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for JobIdDTO (Close Job, Duplicate Job): a job id above 0.
    /// </summary>
    public class JobIdDTOValidator: AbstractValidator<JobIdDTO>
    {
        /// <summary>
        /// Declares the rule of the job id.
        /// </summary>
        public JobIdDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(JobPortalMessages.JobIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for JobPublishDTO (Publish Job): a job id above 0. A publish moment in the past means now; whether the closing date is still
    /// ahead of it is the procedure's rule.
    /// </summary>
    public class JobPublishDTOValidator: AbstractValidator<JobPublishDTO>
    {
        /// <summary>
        /// Declares the rule of the job id.
        /// </summary>
        public JobPublishDTOValidator()
        {
            Include(new JobIdDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for JobReopenDTO (Reopen Job): a job id above 0 and a new closing date of today or later anywhere.
    /// </summary>
    public class JobReopenDTOValidator: AbstractValidator<JobReopenDTO>
    {
        /// <summary>
        /// Declares the rules of the reopen request.
        /// </summary>
        public JobReopenDTOValidator()
        {
            Include(new JobIdDTOValidator());
            RuleFor(input => input.ClosingDate).Must(date => date.HasValue && date.Value.Date >= ConversionHelper.EarliestCalendarDate(DateTime.UtcNow, JobLimits.EarliestUtcOffsetHours)).WithMessage(JobPortalMessages.ClosingDateRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for JobCoverDTO (Cover Photo, JP-D21): a job id above 0 and a JPEG, PNG or WebP image of at most 2 MB (UploadImageValidator).
    /// </summary>
    public class JobCoverDTOValidator: AbstractValidator<JobCoverDTO>
    {
        /// <summary>
        /// Declares the rules of the cover upload.
        /// </summary>
        public JobCoverDTOValidator()
        {
            RuleFor(input => input.JobId).GreaterThan(0).WithMessage(JobPortalMessages.JobIdRequired);
            RuleFor(input => input.File).Cascade(CascadeMode.Stop).NotNull().WithMessage(JobPortalMessages.ImageInvalid).SetValidator(new UploadImageValidator()!);
        }
    }

    /// <summary>
    /// FluentValidation validator for JobDescriptionFileDTO (Job Description File, JP-D21): a job id above 0 and a PDF of at most 5 MB (UploadPdfValidator).
    /// </summary>
    public class JobDescriptionFileDTOValidator: AbstractValidator<JobDescriptionFileDTO>
    {
        /// <summary>
        /// Declares the rules of the file upload.
        /// </summary>
        public JobDescriptionFileDTOValidator()
        {
            RuleFor(input => input.JobId).GreaterThan(0).WithMessage(JobPortalMessages.JobIdRequired);
            RuleFor(input => input.File).Cascade(CascadeMode.Stop).NotNull().WithMessage(JobPortalMessages.PdfInvalid).SetValidator(new UploadPdfValidator()!);
        }
    }

    /// <summary>
    /// FluentValidation validator of an uploaded image (cover photo, employer logo; JP-D21): not empty, at most 2 MB, a declared name of at most 150 characters,
    /// and a JPEG, PNG or WebP image by both its extension and its first bytes, so a renamed file of another kind is refused.
    /// </summary>
    public class UploadImageValidator: AbstractValidator<IFormFile>
    {
        /// <summary>
        /// Declares the rules of the image.
        /// </summary>
        public UploadImageValidator()
        {
            RuleFor(file => file.Length).InclusiveBetween(1, UploadLimits.ImageMaxBytes).WithMessage(JobPortalMessages.ImageInvalid);
            RuleFor(file => file.FileName).MaximumLength(JobLimits.UploadNameMaxLength).WithMessage(JobPortalMessages.FileNameTooLong);
            RuleFor(file => file).Must(file =>
            {
                string extension = Path.GetExtension(file.FileName);
                Span<byte> header = stackalloc byte[UploadLimits.SignatureLength];
                using var stream = file.OpenReadStream();
                int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                ReadOnlySpan<byte> bytes = header[..read];
                bool isPng = bytes.StartsWith(UploadLimits.PngSignature) && string.Equals(extension, UploadLimits.PngExtension, StringComparison.OrdinalIgnoreCase);
                bool isJpeg = bytes.StartsWith(UploadLimits.JpegSignature) && (string.Equals(extension, UploadLimits.JpgExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, UploadLimits.JpegExtension, StringComparison.OrdinalIgnoreCase));
                bool isWebp = read == UploadLimits.SignatureLength && bytes.StartsWith(UploadLimits.RiffSignature) && bytes[UploadLimits.WebpMarkerOffset..].SequenceEqual(UploadLimits.WebpMarker) && string.Equals(extension, UploadLimits.WebpExtension, StringComparison.OrdinalIgnoreCase);
                return isPng || isJpeg || isWebp;
            }).WithMessage(JobPortalMessages.ImageInvalid).When(file => file.Length > 0);
        }
    }

    /// <summary>
    /// FluentValidation validator of an uploaded PDF (job-description file; JP-D21): not empty, at most 5 MB, a declared name of at most 150 characters, and a PDF by
    /// both its extension and its first bytes.
    /// </summary>
    public class UploadPdfValidator: AbstractValidator<IFormFile>
    {
        /// <summary>
        /// Declares the rules of the PDF.
        /// </summary>
        public UploadPdfValidator()
        {
            RuleFor(file => file.Length).InclusiveBetween(1, UploadLimits.PdfMaxBytes).WithMessage(JobPortalMessages.PdfInvalid);
            RuleFor(file => file.FileName).MaximumLength(JobLimits.UploadNameMaxLength).WithMessage(JobPortalMessages.FileNameTooLong);
            RuleFor(file => file).Must(file =>
            {
                Span<byte> header = stackalloc byte[UploadLimits.SignatureLength];
                using var stream = file.OpenReadStream();
                int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                return header[..read].StartsWith(UploadLimits.PdfSignature) && string.Equals(Path.GetExtension(file.FileName), UploadLimits.PdfExtension, StringComparison.OrdinalIgnoreCase);
            }).WithMessage(JobPortalMessages.PdfInvalid).When(file => file.Length > 0);
        }
    }
}
