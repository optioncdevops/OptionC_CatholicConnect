namespace CatholicConnect.Event.API.Validators.Authentication
{
    /// <summary>
    /// FluentValidation validator for CfrLaunchDTO: exactly one of the launch code and the hand-over token is required, each with a maximum length.
    /// </summary>
    public class CfrLaunchDTOValidator: AbstractValidator<CfrLaunchDTO>
    {
        /// <summary>
        /// Declares the rules of the CFR launch request.
        /// </summary>
        public CfrLaunchDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input).Must(input => string.IsNullOrWhiteSpace(input.Code) != string.IsNullOrWhiteSpace(input.Transfer)).WithMessage(EventMessages.LaunchCodeRequired);
            RuleFor(input => input.Code).MaximumLength(AuthenticationLimits.LaunchCodeMaxLength).WithMessage(EventMessages.LaunchCodeTooLong);
            RuleFor(input => input.Transfer).MaximumLength(AuthenticationLimits.LaunchCodeMaxLength).WithMessage(EventMessages.LaunchCodeTooLong);
        }
    }
}
