namespace CatholicConnect.Parish.API.Validators.Authentication
{
    /// <summary>
    /// FluentValidation validator for SwitchParishDTO: a parish identifier is required. Whether the parish is of the user's cluster is a business rule of the
    /// service (checked in the database).
    /// </summary>
    public class SwitchParishDTOValidator: AbstractValidator<SwitchParishDTO>
    {
        /// <summary>
        /// Declares the rules of the parish switch.
        /// </summary>
        public SwitchParishDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.ParishId).GreaterThan(0).WithMessage(ParishMessages.SwitchParishRequired);
        }
    }
}
