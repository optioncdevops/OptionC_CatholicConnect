namespace CatholicConnect.Parish.API.Validators.Prayer
{
    /// <summary>
    /// FluentValidation validator for NovenaMemberQueryDTO: the shared people list rules.
    /// </summary>
    public class NovenaMemberQueryDTOValidator: AbstractValidator<NovenaMemberQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public NovenaMemberQueryDTOValidator()
        {
            Include(new ContentPeopleQueryDTOValidator());
        }
    }
}
