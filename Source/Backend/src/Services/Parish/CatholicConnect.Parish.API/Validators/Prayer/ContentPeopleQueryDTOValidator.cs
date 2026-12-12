namespace CatholicConnect.Parish.API.Validators.Prayer
{
    /// <summary>
    /// FluentValidation validator for ContentPeopleQueryDTO: the shared paging rules, an identifier above 0 and a sort column of the whitelist.
    /// </summary>
    public class ContentPeopleQueryDTOValidator: AbstractValidator<ContentPeopleQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the people list query.
        /// </summary>
        public ContentPeopleQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.PeopleIdRequired);
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is PrayerContentLimits.SortByName or PrayerContentLimits.SortByJoinedAt).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }
}
