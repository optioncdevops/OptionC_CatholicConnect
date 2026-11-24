namespace CatholicConnect.Diocese.API.Validators.Authentication
{
    /// <summary>
    /// FluentValidation validator for CfrLaunchDTO in the Diocese microservice: the launch code is required with a maximum length, and the optional entity-type hint has a maximum length.
    /// </summary>
    public class CfrLaunchDTOValidator: AbstractValidator<CfrLaunchDTO>
    {
        /// <summary>
        /// Declares the rules of the CFR launch request.
        /// </summary>
        public CfrLaunchDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Code).NotEmpty().WithMessage(DioceseMessages.LaunchCodeRequired).MaximumLength(AuthenticationLimits.LaunchCodeMaxLength).WithMessage(DioceseMessages.LaunchCodeTooLong);
            RuleFor(input => input.EntityType).MaximumLength(AuthenticationLimits.LaunchEntityTypeMaxLength).WithMessage(DioceseMessages.LaunchEntityTypeTooLong);
        }
    }
}
