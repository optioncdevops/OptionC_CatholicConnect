namespace CatholicConnect.JobPortal.API.Validators.Authentication
{
    /// <summary>
    /// FluentValidation validator for CfrLaunchDTO: the CFR launch code is required and at most AuthenticationLimits.LaunchCodeMaxLength characters.
    /// </summary>
    public class CfrLaunchDTOValidator: AbstractValidator<CfrLaunchDTO>
    {
        /// <summary>
        /// Declares the rules of the launch code.
        /// </summary>
        public CfrLaunchDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Code).NotEmpty().WithMessage(JobPortalMessages.LaunchCodeRequired).MaximumLength(AuthenticationLimits.LaunchCodeMaxLength).WithMessage(JobPortalMessages.LaunchCodeTooLong);
        }
    }
}
