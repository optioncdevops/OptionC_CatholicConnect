namespace CatholicConnect.Diocese.API.Validators.MinistryGroup
{
    /// <summary>
    /// FluentValidation validator for MinistryGroupQueryDTO ("my groups"): the shared paging, search and sort rules (PagedQueryDTOValidator).
    /// </summary>
    public class MinistryGroupQueryDTOValidator: AbstractValidator<MinistryGroupQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public MinistryGroupQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for MinistryGroupDetailQueryDTO (one page of the members, activities or minutes of a group): the group plus the shared paging, search and sort rules.
    /// </summary>
    public class MinistryGroupDetailQueryDTOValidator: AbstractValidator<MinistryGroupDetailQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the details query.
        /// </summary>
        public MinistryGroupDetailQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(query => query.MinistryId).GreaterThan(0).WithMessage(DioceseMessages.GroupIdRequired);
        }
    }
}
