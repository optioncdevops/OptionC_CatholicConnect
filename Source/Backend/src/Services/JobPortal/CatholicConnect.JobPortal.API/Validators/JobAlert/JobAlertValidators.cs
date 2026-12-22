namespace CatholicConnect.JobPortal.API.Validators.JobAlert
{
    /// <summary>
    /// FluentValidation validator for JobAlertDTO (phase JP6, PHASE.md D6-2, D6-3): a name of 1 to 100 characters after trimming (ConversionHelper.TrimSqlWhitespace,
    /// the same trim JobAlertRepository applies before binding, so the length checked is the length stored), Daily or Weekly, keywords up to 100 characters and
    /// the filter shapes (ids above 0, at most 6 employment and 3 workplace types, no id twice, a hiring kind of 1 to 4), each with its own message. Whether each
    /// id exists, the name is free and the account has fewer than 10 alerts is the procedure's rule (422 / 409).
    /// </summary>
    public class JobAlertDTOValidator: AbstractValidator<JobAlertDTO>
    {
        /// <summary>
        /// Declares the rules of an alert.
        /// </summary>
        public JobAlertDTOValidator()
        {
            RuleFor(input => input.Name).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(JobPortalMessages.JobAlertNameRequired)
                .Must(name => name is null || ConversionHelper.TrimSqlWhitespace(name)!.Length <= JobAlertLimits.NameMaxLength).WithMessage(JobPortalMessages.JobAlertNameTooLong);
            RuleFor(input => input.Frequency).InclusiveBetween((int)AlertFrequency.Daily, (int)AlertFrequency.Weekly).WithMessage(JobPortalMessages.JobAlertFrequencyInvalid);
            RuleFor(input => input.Search).MaximumLength(JobAlertLimits.SearchMaxLength).WithMessage(JobPortalMessages.JobAlertSearchTooLong).When(input => input.Search is not null);
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(JobPortalMessages.JobAlertCategoryInvalid).When(input => input.CategoryId.HasValue);
            RuleFor(input => input.EmploymentTypeIds).Must(ids => ids!.Count <= JobAlertLimits.EmploymentTypeIdsMax).WithMessage(JobPortalMessages.JobAlertEmploymentTypesTooMany)
                .Must(ids => ids!.TrueForAll(id => id is >= (int)DefaultNumber.One and <= byte.MaxValue) && ids.Distinct().Count() == ids.Count).WithMessage(JobPortalMessages.JobAlertEmploymentTypeInvalid)
                .When(input => input.EmploymentTypeIds is not null);
            RuleFor(input => input.WorkplaceTypeIds).Must(ids => ids!.Count <= JobAlertLimits.WorkplaceTypeIdsMax).WithMessage(JobPortalMessages.JobAlertWorkplaceTypesTooMany)
                .Must(ids => ids!.TrueForAll(id => id is >= (int)DefaultNumber.One and <= byte.MaxValue) && ids.Distinct().Count() == ids.Count).WithMessage(JobPortalMessages.JobAlertWorkplaceTypeInvalid)
                .When(input => input.WorkplaceTypeIds is not null);
            RuleFor(input => input.HiringKind).InclusiveBetween((int)HiringKind.Diocese, (int)HiringKind.Organization).WithMessage(JobPortalMessages.JobAlertHiringKindInvalid).When(input => input.HiringKind.HasValue);
            RuleFor(input => input.DioceseId).GreaterThan(0).WithMessage(JobPortalMessages.JobAlertDioceseInvalid).When(input => input.DioceseId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for JobAlertUpdateDTO: the rules of JobAlertDTOValidator and an alert id above 0.
    /// </summary>
    public class JobAlertUpdateDTOValidator: AbstractValidator<JobAlertUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of an alert update.
        /// </summary>
        public JobAlertUpdateDTOValidator()
        {
            Include(new JobAlertDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(JobPortalMessages.JobAlertNotFound);
        }
    }

    /// <summary>
    /// FluentValidation validator for JobAlertPauseDTO: an alert id above 0.
    /// </summary>
    public class JobAlertPauseDTOValidator: AbstractValidator<JobAlertPauseDTO>
    {
        /// <summary>
        /// Declares the rules of a pause or resume.
        /// </summary>
        public JobAlertPauseDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(JobPortalMessages.JobAlertNotFound);
        }
    }

    /// <summary>
    /// FluentValidation validator for JobAlertJobsQueryDTO: the shared paging rules (PagedQueryDTOValidator), a page size of at most 50 and an alert id above 0.
    /// </summary>
    public class JobAlertJobsQueryDTOValidator: AbstractValidator<JobAlertJobsQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the Alert Jobs query.
        /// </summary>
        public JobAlertJobsQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(query => query.PageSize).LessThanOrEqualTo(JobAlertLimits.PageSizeMax).WithMessage(JobPortalMessages.SeekerPageSizeInvalid);
            RuleFor(query => query.Id).GreaterThan(0).WithMessage(JobPortalMessages.JobAlertNotFound);
        }
    }
}
