namespace CatholicConnect.Parish.API.Validators.ParishCongregation
{
    /// <summary>
    /// FluentValidation validator for CongregationParishViewQueryDTO (the Congregations and Religious Serving Here tabs of the Religious Congregations page): the shared
    /// paging, search and sort rules and a valid type filter (1 Men, 2 Women).
    /// </summary>
    public class CongregationParishViewQueryDTOValidator: AbstractValidator<CongregationParishViewQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public CongregationParishViewQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.CongregationType).Must(type => type is (byte)CongregationType.Men or (byte)CongregationType.Women).WithMessage(DPCommonMessages.CongregationTypeInvalid).When(input => input.CongregationType.HasValue);
        }
    }
}
