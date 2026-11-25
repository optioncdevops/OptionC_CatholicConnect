namespace CatholicConnect.Event.API.Validators.RoleRight
{
    /// <summary>
    /// FluentValidation validator for RoleRightQueryDTO (the role of the Role Rights grid): the role is a positive number.
    /// </summary>
    public class RoleRightQueryDTOValidator: AbstractValidator<RoleRightQueryDTO>
    {
        /// <summary>
        /// Declares the rule of the role.
        /// </summary>
        public RoleRightQueryDTOValidator()
        {
            RuleFor(input => input.RoleId).GreaterThan(0).WithMessage(EventMessages.RoleRightRoleRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for RoleRightItemDTO (one page right): a positive page identifier and an access of 0 (None), 1 (Read/Write) or 2 (Read Only).
    /// </summary>
    public class RoleRightItemDTOValidator: AbstractValidator<RoleRightItemDTO>
    {
        /// <summary>
        /// Declares the rules of the page and the access.
        /// </summary>
        public RoleRightItemDTOValidator()
        {
            RuleFor(input => input.FeatureId).GreaterThan(0).WithMessage(EventMessages.RoleRightFeatureInvalid);
            RuleFor(input => input.AccessRight).InclusiveBetween((int)AccessRight.Deny, (int)AccessRight.ReadOnly).WithMessage(EventMessages.RoleRightAccessInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for RoleRightDTO (the Save button of the Role Rights page): the role rule of RoleRightQueryDTOValidator, at least one page right, each right valid and no page twice.
    /// Whether a page exists and is not a section header is a business rule of the procedure.
    /// </summary>
    public class RoleRightDTOValidator: AbstractValidator<RoleRightDTO>
    {
        /// <summary>
        /// Declares the rules of the role and the list of page rights.
        /// </summary>
        public RoleRightDTOValidator()
        {
            Include(new RoleRightQueryDTOValidator());
            RuleFor(input => input.Rights).NotEmpty().WithMessage(EventMessages.RoleRightRightsRequired);
            RuleForEach(input => input.Rights).SetValidator(new RoleRightItemDTOValidator());
            RuleFor(input => input.Rights).Must(rights => rights.Select(right => right.FeatureId).Distinct().Count() == rights.Count).WithMessage(EventMessages.RoleRightDuplicate);
        }
    }
}
