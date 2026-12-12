namespace CatholicConnect.Parish.API.Validators.Prayer
{
    /// <summary>
    /// FluentValidation validator for AdorationAdorerQueryDTO: the shared people list rules.
    /// </summary>
    public class AdorationAdorerQueryDTOValidator: AbstractValidator<AdorationAdorerQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public AdorationAdorerQueryDTOValidator()
        {
            Include(new ContentPeopleQueryDTOValidator());
        }
    }
}
