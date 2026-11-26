namespace CatholicConnect.Parish.API.Validators.BaseCommunity
{
    /// <summary>
    /// FluentValidation validator for BaseCommunityDTO: the rules an add and an update share (the name and the area covered required and within their columns, the
    /// establishment date required and not in the future, the description within its column). Whether the name is free in the parish is a rule of the procedure.
    /// </summary>
    public class BaseCommunityDTOValidator: AbstractValidator<BaseCommunityDTO>
    {
        /// <summary>
        /// Declares the shared rules.
        /// </summary>
        public BaseCommunityDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishMessages.BaseCommunityNameRequired).MaximumLength(BaseCommunityLimits.NameMaxLength).WithMessage(ParishMessages.BaseCommunityNameTooLong);
            RuleFor(input => input.AreaCovered).NotEmpty().WithMessage(ParishMessages.AreaCoveredRequired).MaximumLength(BaseCommunityLimits.AreaMaxLength).WithMessage(ParishMessages.AreaCoveredTooLong);
            RuleFor(input => input.EstablishedOn).NotNull().WithMessage(ParishMessages.EstablishmentDateRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.EstablishmentDateInFuture);
            RuleFor(input => input.Description).MaximumLength(BaseCommunityLimits.DescriptionMaxLength).WithMessage(ParishMessages.DescriptionTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for BaseCommunityUpdateDTO: the shared rules, the identifier and the president (a positive id when given). Whether the president
    /// heads a family of the community is a rule of the procedure.
    /// </summary>
    public class BaseCommunityUpdateDTOValidator: AbstractValidator<BaseCommunityUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public BaseCommunityUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new BaseCommunityDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.BaseCommunityInvalid);
            RuleFor(input => input.PresidentMemberId).GreaterThan(0).WithMessage(ParishMessages.BaseCommunityPresidentInvalid).When(input => input.PresidentMemberId is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for BaseCommunityQueryDTO: the shared paging, search and sort rules.
    /// </summary>
    public class BaseCommunityQueryDTOValidator: AbstractValidator<BaseCommunityQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public BaseCommunityQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for BaseCommunityFamilyQueryDTO: the community and the shared paging, search and sort rules.
    /// </summary>
    public class BaseCommunityFamilyQueryDTOValidator: AbstractValidator<BaseCommunityFamilyQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the families query.
        /// </summary>
        public BaseCommunityFamilyQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.BaseCommunityId).GreaterThan(0).WithMessage(ParishMessages.BaseCommunityInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for BaseCommunityMemberQueryDTO: the community and the shared paging, search and sort rules.
    /// </summary>
    public class BaseCommunityMemberQueryDTOValidator: AbstractValidator<BaseCommunityMemberQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the members query.
        /// </summary>
        public BaseCommunityMemberQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.BaseCommunityId).GreaterThan(0).WithMessage(ParishMessages.BaseCommunityInvalid);
        }
    }
}
