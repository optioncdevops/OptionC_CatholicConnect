namespace CatholicConnect.Parish.API.Validators.PersonSearch
{
    /// <summary>
    /// FluentValidation validator for PersonSearchQueryDTO (the person picker of the ministry member dialogs): the shared paging and search rules and a person type of
    /// the list.
    /// </summary>
    public class PersonSearchQueryDTOValidator: AbstractValidator<PersonSearchQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the picker query.
        /// </summary>
        public PersonSearchQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.PersonType).Must(type => PersonSearchType.All.Contains(type)).WithMessage(ParishMessages.PersonTypeInvalid);
        }
    }
}
