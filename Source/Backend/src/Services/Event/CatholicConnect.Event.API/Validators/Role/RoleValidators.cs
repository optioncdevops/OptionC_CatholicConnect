namespace CatholicConnect.Event.API.Validators.Role
{
    /// <summary>
    /// FluentValidation validator for RoleDTO (the add and the rename form): the role name (required, at most 50 characters) of letters, digits, spaces, apostrophes, hyphens,
    /// dots, ampersands and parentheses. Whether a role of the organisation already has the name is a business rule of the procedure.
    /// </summary>
    public class RoleDTOValidator: AbstractValidator<RoleDTO>
    {
        /// <summary>
        /// Declares the rules of the role name.
        /// </summary>
        public RoleDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.RoleName).NotEmpty().WithMessage(EventMessages.RoleNameRequired).Must(name => name.Trim().Length is >= 1 and <= RoleLimits.NameMaxLength).WithMessage(EventMessages.RoleNameRequired).Matches(RoleLimits.NamePattern).WithMessage(EventMessages.RoleNameInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for RoleQueryDTO (the Roles list): the shared paging, search and sort rules (PagedQueryDTOValidator).
    /// </summary>
    public class RoleQueryDTOValidator: AbstractValidator<RoleQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public RoleQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }
}
