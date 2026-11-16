namespace CatholicConnect.Diocese.API.Validators.UserRight
{
    /// <summary>
    /// FluentValidation validator for UserRightScopeDTO (get the rights): the role is a positive identifier. Whether the diocese can edit the role is a business
    /// rule of the procedure.
    /// </summary>
    public class UserRightScopeDTOValidator: AbstractValidator<UserRightScopeDTO>
    {
        /// <summary>
        /// Declares the rules of the scope of the rights.
        /// </summary>
        public UserRightScopeDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.RoleId).GreaterThan(0).WithMessage(DioceseMessages.RoleRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for UserRightItemDTO (one right of a save): a feature is given and the access right is 0, 1 or 2.
    /// </summary>
    public class UserRightItemDTOValidator: AbstractValidator<UserRightItemDTO>
    {
        /// <summary>
        /// Declares the rules of one right.
        /// </summary>
        public UserRightItemDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.FeatureId).GreaterThan(0).WithMessage(DioceseMessages.RightFeatureRequired);
            RuleFor(input => input.AccessRight).InclusiveBetween(0, UserRightLimits.MaxAccessRight).WithMessage(DioceseMessages.RightAccessInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for UserRightDTO (save the rights): the scope rules, at least one and at most UserRightLimits.MaxRights rights, no empty entry,
    /// no feature twice, and the rules of every right. Which features are pages of the menu is a business rule of the procedure.
    /// </summary>
    public class UserRightDTOValidator: AbstractValidator<UserRightDTO>
    {
        /// <summary>
        /// Declares the rules of the save.
        /// </summary>
        public UserRightDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new UserRightScopeDTOValidator());
            RuleFor(input => input.Rights)
                .NotEmpty().WithMessage(DioceseMessages.RightsRequired)
                .Must(rights => rights.Count <= UserRightLimits.MaxRights).WithMessage(DioceseMessages.RightsTooMany)
                .Must(rights => rights.TrueForAll(right => right is not null)).WithMessage(DioceseMessages.RightsItemMissing)
                .Must(rights => rights.Select(right => right.FeatureId).Distinct().Count() == rights.Count).WithMessage(DioceseMessages.RightsDuplicate);
            RuleForEach(input => input.Rights).SetValidator(new UserRightItemDTOValidator());
        }
    }
}
