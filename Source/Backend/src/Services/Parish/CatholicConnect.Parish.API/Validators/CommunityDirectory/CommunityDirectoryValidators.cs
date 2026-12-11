namespace CatholicConnect.Parish.API.Validators.CommunityDirectory
{
    /// <summary>
    /// FluentValidation validator for CommunityDirectoryQueryDTO (staff list and search): the shared paging, search and sort rules (the parish is the token's).
    /// The sort column is whitelisted by the procedure (any other value sorts by name).
    /// </summary>
    public class CommunityDirectoryQueryDTOValidator: AbstractValidator<CommunityDirectoryQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the family and staff list queries.
        /// </summary>
        public CommunityDirectoryQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for CommunityDirectoryMinistryQueryDTO: the shared paging, search and sort rules plus a ministry kind of 1 association,
    /// 2 council or 4 community.
    /// </summary>
    public class CommunityDirectoryMinistryQueryDTOValidator: AbstractValidator<CommunityDirectoryMinistryQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the ministry list query.
        /// </summary>
        public CommunityDirectoryMinistryQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Kind).IsInEnum().WithMessage(ParishMessages.CommunityDirectoryKindInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for CommunityDirectoryFamilyQueryDTO: the shared paging, search and sort rules plus an optional letter A to Z.
    /// </summary>
    public class CommunityDirectoryFamilyQueryDTOValidator: AbstractValidator<CommunityDirectoryFamilyQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the families query.
        /// </summary>
        public CommunityDirectoryFamilyQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Letter).Matches(CommunityDirectoryLimits.LetterPattern).When(input => !string.IsNullOrEmpty(input.Letter)).WithMessage(ParishMessages.CommunityDirectoryLetterInvalid);
        }
    }
}
