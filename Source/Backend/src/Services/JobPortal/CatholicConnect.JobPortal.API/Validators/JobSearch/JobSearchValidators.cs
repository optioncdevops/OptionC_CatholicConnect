namespace CatholicConnect.JobPortal.API.Validators.JobSearch
{
    /// <summary>
    /// FluentValidation validator for FindJobsQueryDTO (Find Jobs, PHASE.md D4-2): a page from 1 to Paging.MaxPageNumber of 1 to JobSearchLimits.PageSizeMax rows,
    /// a search of at most JobSearchLimits.SearchMaxLength characters, a sort of "1", "2" or "3" when sent, and each filter one of its choices (ids above 0, at most
    /// six employment types and three workplace types of 1 to 255 each once, a hiring kind 1 to 4, posted within 1, 7 or 30 days, closing within 7 days). The
    /// procedure checks the id lists again; an id that does not exist matches no job.
    /// Does not include PagedQueryDTOValidator (rule 0.26 deviation, kept on purpose): the contract of D4-2 sends the sort as "1", "2" or "3", which the shared
    /// sort column pattern (Paging.SortByPattern, a name starting with a letter) refuses, so the page, page size and search rules are written here instead.
    /// </summary>
    public class FindJobsQueryDTOValidator: AbstractValidator<FindJobsQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the Find Jobs query.
        /// </summary>
        public FindJobsQueryDTOValidator()
        {
            RuleFor(query => query.PageNumber).GreaterThanOrEqualTo(Paging.DefaultPageNumber).WithMessage(ValidationMessages.PageNumberInvalid).LessThanOrEqualTo(Paging.MaxPageNumber).WithMessage(ValidationMessages.PageNumberTooLarge);
            RuleFor(query => query.PageSize).InclusiveBetween(Paging.MinPageSize, JobSearchLimits.PageSizeMax).WithMessage(JobPortalMessages.SeekerPageSizeInvalid);
            RuleFor(query => query.Search).MaximumLength(JobSearchLimits.SearchMaxLength).WithMessage(ValidationMessages.SearchTooLong);
            RuleFor(query => query.SortBy).Must(sortBy => JobSearchLimits.SortValues.Contains(sortBy)).WithMessage(JobPortalMessages.JobSortInvalid).When(query => !string.IsNullOrEmpty(query.SortBy));
            RuleFor(query => query.CategoryId).GreaterThan(0).WithMessage(JobPortalMessages.JobFilterInvalid).When(query => query.CategoryId.HasValue);
            RuleFor(query => query.EmploymentTypeIds).Must(ids => ids!.Count <= JobSearchLimits.EmploymentTypeIdsMax && ids.TrueForAll(id => id is >= (int)DefaultNumber.One and <= byte.MaxValue) && ids.Distinct().Count() == ids.Count).WithMessage(JobPortalMessages.JobFilterInvalid).When(query => query.EmploymentTypeIds is not null);
            RuleFor(query => query.WorkplaceTypeIds).Must(ids => ids!.Count <= JobSearchLimits.WorkplaceTypeIdsMax && ids.TrueForAll(id => id is >= (int)DefaultNumber.One and <= byte.MaxValue) && ids.Distinct().Count() == ids.Count).WithMessage(JobPortalMessages.JobFilterInvalid).When(query => query.WorkplaceTypeIds is not null);
            RuleFor(query => query.HiringKind).InclusiveBetween((int)HiringKind.Diocese, (int)HiringKind.Organization).WithMessage(JobPortalMessages.JobFilterInvalid).When(query => query.HiringKind.HasValue);
            RuleFor(query => query.DioceseId).GreaterThan(0).WithMessage(JobPortalMessages.JobFilterInvalid).When(query => query.DioceseId.HasValue);
            RuleFor(query => query.PostedWithinDays).Must(days => JobSearchLimits.PostedWithinDays.Contains(days!.Value)).WithMessage(JobPortalMessages.JobFilterInvalid).When(query => query.PostedWithinDays.HasValue);
            RuleFor(query => query.ClosingWithinDays).Must(days => JobSearchLimits.ClosingWithinDays.Contains(days!.Value)).WithMessage(JobPortalMessages.JobFilterInvalid).When(query => query.ClosingWithinDays.HasValue);
        }
    }

    /// <summary>
    /// The rules of the Employer keys (IEmployerKey), included by EmployerKeyDTOValidator and EmployerJobsQueryDTOValidator (IValidator is contravariant, so
    /// one validator of the interface serves both DTOs): a unit kind of diocese, parish or organization and a unit id above 0. Whether the unit has a job the
    /// seeker may see is the procedure's rule (404).
    /// </summary>
    public class EmployerKeyValidator: AbstractValidator<IEmployerKey>
    {
        /// <summary>
        /// Declares the rules of the employer keys.
        /// </summary>
        public EmployerKeyValidator()
        {
            RuleFor(key => key.UnitKind).InclusiveBetween((int)HiringKind.Diocese, (int)HiringKind.Organization).WithMessage(JobPortalMessages.EmployerKeyInvalid);
            RuleFor(key => key.UnitId).GreaterThan(0).WithMessage(JobPortalMessages.EmployerKeyInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for EmployerKeyDTO (the employer page and its logo, D4-4): the employer keys of EmployerKeyValidator.
    /// </summary>
    public class EmployerKeyDTOValidator: AbstractValidator<EmployerKeyDTO>
    {
        /// <summary>
        /// Declares the rules of the employer keys.
        /// </summary>
        public EmployerKeyDTOValidator()
        {
            Include(new EmployerKeyValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for EmployerJobsQueryDTO (the jobs of the employer page): the employer keys of EmployerKeyValidator, the shared paging,
    /// search and sort rules (PagedQueryDTOValidator) and, stricter on top, a page size of at most JobSearchLimits.PageSizeMax. Always newest first (no sort).
    /// </summary>
    public class EmployerJobsQueryDTOValidator: AbstractValidator<EmployerJobsQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the employer jobs query.
        /// </summary>
        public EmployerJobsQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            Include(new EmployerKeyValidator());
            RuleFor(query => query.PageSize).LessThanOrEqualTo(JobSearchLimits.PageSizeMax).WithMessage(JobPortalMessages.SeekerPageSizeInvalid);
        }
    }
}
