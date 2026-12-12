namespace CatholicConnect.Parish.API.Validators.Prayer
{
    /// <summary>
    /// FluentValidation validator for AdorationDTO: an adoration hour is named.
    /// </summary>
    public class AdorationDTOValidator: AbstractValidator<AdorationDTO>
    {
        /// <summary>
        /// Declares the rules of the sign-up.
        /// </summary>
        public AdorationDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.AdorationHourNotFound);
        }
    }
}
