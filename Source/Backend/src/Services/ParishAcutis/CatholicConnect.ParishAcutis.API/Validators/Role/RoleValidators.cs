namespace CatholicConnect.ParishAcutis.API.Validators.Role
{
    /// <summary>
    /// FluentValidation validator for RoleKeyDTO: the role identifier is a positive number.
    /// </summary>
    public class RoleKeyDTOValidator: AbstractValidator<RoleKeyDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public RoleKeyDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(RoleMessages.IdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for RoleBaseDTO: the name is required and at most the column length.
    /// </summary>
    public class RoleBaseDTOValidator: AbstractValidator<RoleBaseDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public RoleBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(RoleMessages.NameRequired);
            RuleFor(input => input.Name).MaximumLength(RoleLimits.NameMaxLength).WithMessage(RoleMessages.NameTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for RoleDTO (the add form): the shared name rules.
    /// </summary>
    public class RoleDTOValidator: AbstractValidator<RoleDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public RoleDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new RoleBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for RoleUpdateDTO (the edit form): the shared name rules and a positive identifier.
    /// </summary>
    public class RoleUpdateDTOValidator: AbstractValidator<RoleUpdateDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public RoleUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new RoleBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(RoleMessages.IdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for RoleQueryDTO: the shared paging, search and sort rules.
    /// </summary>
    public class RoleQueryDTOValidator: AbstractValidator<RoleQueryDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public RoleQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }
}
