namespace CatholicConnect.ParishAcutis.API.Validators.UserRight
{
    /// <summary>
    /// FluentValidation validator for UserRightPortalDTO (the role list): the portal is the Acutis, the Diocese or the Parish portal, a given diocese or parish is a positive
    /// identifier, and all dioceses or all parishes (ApplyToAll) is asked only for the Diocese or Parish portal. Whether the diocese or parish exists is a business rule of the procedure.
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
            RuleFor(input => input.DioceseId).GreaterThan(0).WithMessage(ParishAcutisMessages.RightDioceseValueInvalid).When(input => input.DioceseId is not null);
            RuleFor(input => input.ParishId).GreaterThan(0).WithMessage(ParishAcutisMessages.RightParishValueInvalid).When(input => input.ParishId is not null);
            RuleFor(input => input.ApplyToAll).Equal(false).WithMessage(ParishAcutisMessages.RightApplyToAllPortalInvalid).When(input => input.PortalId == (int)UserRightPortal.Acutis);
        }
    }

    /// <summary>
    /// FluentValidation validator for UserRightScopeDTO (get the rights): the portal rules, the role and, unless all dioceses or all parishes are asked for (ApplyToAll), the
    /// diocese for the Diocese portal and the parish for the Parish portal.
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
            RuleFor(input => input.DioceseId).NotNull().WithMessage(ParishAcutisMessages.RightDioceseRequired).When(input => input.PortalId == (int)UserRightPortal.Diocese && !input.ApplyToAll);
            RuleFor(input => input.ParishId).NotNull().WithMessage(ParishAcutisMessages.RightParishRequired).When(input => input.PortalId == (int)UserRightPortal.Parish && !input.ApplyToAll);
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

    /// <summary>
    /// FluentValidation validator for UserRightDioceseQueryDTO: the shared paging and search rules (PagedQueryDTOValidator).
    /// </summary>
    public class UserRightDioceseQueryDTOValidator: AbstractValidator<UserRightDioceseQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the diocese selector query.
        /// </summary>
        public UserRightDioceseQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for UserRightParishQueryDTO: the paging and the search rules of the shared query validator and a valid diocese filter when one is given.
    /// </summary>
    public class UserRightParishQueryDTOValidator: AbstractValidator<UserRightParishQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the parish selector query.
        /// </summary>
        public UserRightParishQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.DioceseId).GreaterThan(0).WithMessage(ParishAcutisMessages.RightDioceseValueInvalid).When(input => input.DioceseId is not null);
        }
    }
}
