namespace CatholicConnect.Parish.API.Validators.MyMinistry
{
    /// <summary>
    /// FluentValidation validator for MyMinistryQueryDTO: the shared paging, search and sort rules and the ministry (a positive id). Whether the ministry is the
    /// user's is decided by the procedure.
    /// </summary>
    public class MyMinistryQueryDTOValidator: AbstractValidator<MyMinistryQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the activities and meetings queries.
        /// </summary>
        public MyMinistryQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.MyMinistryInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for MyMinistryPeopleQueryDTO: the rules of the person picker query (paging, search, kind of person) and the ministry (a
    /// positive id). Whether the caller is an office bearer of the ministry is decided by the service.
    /// </summary>
    public class MyMinistryPeopleQueryDTOValidator: AbstractValidator<MyMinistryPeopleQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the person picker query of Groups.
        /// </summary>
        public MyMinistryPeopleQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PersonSearchQueryDTOValidator());
            RuleFor(input => input.MinistryId).GreaterThan(0).WithMessage(ParishMessages.MyMinistryInvalid);
        }
    }
}
