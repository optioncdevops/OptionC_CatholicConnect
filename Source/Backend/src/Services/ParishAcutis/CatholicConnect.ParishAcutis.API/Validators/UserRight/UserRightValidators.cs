namespace CatholicConnect.ParishAcutis.API.Validators.UserRight
{
    /// <summary>
    /// FluentValidation validator for UserRightPortalDTO (the role list): the portal is the Acutis, the Diocese or the Parish portal. The Diocese and Parish portals are
    /// common places (no diocese and no parish is chosen), so the request carries no such identifier.
    /// </summary>
    public class UserRightPortalDTOValidator: AbstractValidator<UserRightPortalDTO>
    {
        /// <summary>
        /// Declares the rules of the portal selection.
        /// </summary>
        public UserRightPortalDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.PortalId).InclusiveBetween((int)UserRightPortal.Acutis, (int)UserRightPortal.Parish).WithMessage(ParishAcutisMessages.RightPortalInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for UserRightScopeDTO (get the rights): the portal rules and the role.
    /// </summary>
    public class UserRightScopeDTOValidator: AbstractValidator<UserRightScopeDTO>
    {
        /// <summary>
        /// Declares the rules of the scope of the rights.
        /// </summary>
        public UserRightScopeDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new UserRightPortalDTOValidator());
            RuleFor(input => input.RoleId).GreaterThan(0).WithMessage(ParishAcutisMessages.RoleRequired);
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
            RuleFor(input => input.FeatureId).GreaterThan(0).WithMessage(ParishAcutisMessages.RightFeatureRequired);
            RuleFor(input => input.AccessRight).InclusiveBetween(0, UserRightLimits.MaxAccessRight).WithMessage(ParishAcutisMessages.RightAccessInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for UserRightDTO (save the rights): the scope rules, at least one and at most UserRightLimits.MaxRights rights, no empty entry,
    /// no feature twice, and the rules of every right. Which features are pages of the portal is a business rule of the procedure.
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
                .NotEmpty().WithMessage(ParishAcutisMessages.RightsRequired)
                .Must(rights => rights.Count <= UserRightLimits.MaxRights).WithMessage(ParishAcutisMessages.RightsTooMany)
                .Must(rights => rights.TrueForAll(right => right is not null)).WithMessage(ParishAcutisMessages.RightsItemMissing)
                .Must(rights => rights.Select(right => right.FeatureId).Distinct().Count() == rights.Count).WithMessage(ParishAcutisMessages.RightsDuplicate);
            RuleForEach(input => input.Rights).SetValidator(new UserRightItemDTOValidator());
        }
    }
}
