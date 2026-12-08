namespace CatholicConnect.JobPortal.API.Validators.Authentication
{
    /// <summary>
    /// FluentValidation validator for ChooseAccountDTO: an account id above 0 is required.
    /// </summary>
    public class ChooseAccountDTOValidator: AbstractValidator<ChooseAccountDTO>
    {
        /// <summary>
        /// Declares the rule of the account id.
        /// </summary>
        public ChooseAccountDTOValidator()
        {
            RuleFor(input => input.AccountId).GreaterThan((int)DefaultNumber.Zero).WithMessage(JobPortalMessages.AccountIdRequired);
        }
    }
}
