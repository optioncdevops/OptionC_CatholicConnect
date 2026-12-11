namespace CatholicConnect.Institution.API.Validators.Profile
{
    /// <summary>
    /// FluentValidation validator for ProfileDTO: the first and last name are required and at most 100 characters (dbo.UserDetails).
    /// </summary>
    public class ProfileDTOValidator: AbstractValidator<ProfileDTO>
    {
        /// <summary>
        /// Declares the rules of the My Profile form.
        /// </summary>
        public ProfileDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.FirstName).NotEmpty().WithMessage(InstitutionMessages.FirstNameRequired).MaximumLength(AuthenticationLimits.NameMaxLength).WithMessage(InstitutionMessages.FirstNameTooLong);
            RuleFor(input => input.LastName).NotEmpty().WithMessage(InstitutionMessages.LastNameRequired).MaximumLength(AuthenticationLimits.NameMaxLength).WithMessage(InstitutionMessages.LastNameTooLong);
        }
    }
}
