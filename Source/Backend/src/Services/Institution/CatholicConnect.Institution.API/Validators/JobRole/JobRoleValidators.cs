namespace CatholicConnect.Institution.API.Validators.JobRole
{
    /// <summary>
    /// FluentValidation validator for JobRoleBaseDTO (the Add Job Role dialog, IN32): the name is required and at most 100 characters (Institution.JobRole.Name), a category is
    /// chosen and the display order is 0 to 9999. Whether the name is free and the category active are rules of the procedure (-2, -3).
    /// </summary>
    public class JobRoleBaseDTOValidator: AbstractValidator<JobRoleBaseDTO>
    {
        /// <summary>
        /// Declares the rules of the job role fields.
        /// </summary>
        public JobRoleBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(JobRoleMessages.NameRequired).MaximumLength(JobRoleLimits.NameMaxLength).WithMessage(JobRoleMessages.NameTooLong);
            RuleFor(input => input.RoleCategoryId).GreaterThan(0).WithMessage(JobRoleMessages.CategoryRequired);
            RuleFor(input => input.DisplayOrder).InclusiveBetween(0, JobRoleLimits.DisplayOrderMax).WithMessage(JobRoleMessages.DisplayOrderInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for JobRoleDTO (the Edit Job Role dialog): a role is given, then the rules of JobRoleBaseDTOValidator.
    /// </summary>
    public class JobRoleDTOValidator: AbstractValidator<JobRoleDTO>
    {
        /// <summary>
        /// Declares the rules of the edit.
        /// </summary>
        public JobRoleDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(JobRoleMessages.JobRoleRequired);
            Include(new JobRoleBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for JobRoleQueryDTO (the Job Roles list): the shared paging rules and a sort column of the whitelist (name, category, displayOrder, status).
    /// </summary>
    public class JobRoleQueryDTOValidator: AbstractValidator<JobRoleQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public JobRoleQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is JobRoleLimits.SortByName or JobRoleLimits.SortByCategory or JobRoleLimits.SortByDisplayOrder or JobRoleLimits.SortByStatus).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }
}
