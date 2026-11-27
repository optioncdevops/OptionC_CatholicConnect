namespace CatholicConnect.Congregation.API.Validators.House
{
    /// <summary>
    /// FluentValidation validator for HouseOptionQueryDTO (House/GetHouseOptions): a positive presence when given and a search text that fits the procedure parameter.
    /// </summary>
    public class HouseOptionQueryDTOValidator: AbstractValidator<HouseOptionQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the options query.
        /// </summary>
        public HouseOptionQueryDTOValidator()
        {
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(CongregationMessages.PresenceInvalid).When(input => input.PresenceId.HasValue);
            RuleFor(input => input.Search).MaximumLength(Constant.Paging.MaxSearchLength).WithMessage(ValidationMessages.SearchTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for HouseQueryDTO (House/GetHouses): the paging rules and a positive presence when given.
    /// </summary>
    public class HouseQueryDTOValidator: AbstractValidator<HouseQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the house list query.
        /// </summary>
        public HouseQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(CongregationMessages.PresenceInvalid).When(input => input.PresenceId.HasValue);
        }
    }
}
