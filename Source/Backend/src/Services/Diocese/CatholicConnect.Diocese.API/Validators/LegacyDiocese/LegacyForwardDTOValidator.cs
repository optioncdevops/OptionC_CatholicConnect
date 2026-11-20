namespace CatholicConnect.Diocese.API.Validators.LegacyDiocese
{
    /// <summary>
    /// FluentValidation validator for LegacyForwardDTO in the Diocese microservice: the legacy controller and action of a forwarded call are
    /// required, at most LegacyDioceseLimits.NameMaxLength characters, and made of letters and digits only, so nothing but a plain route segment
    /// can reach the allow-list check.
    /// </summary>
    public partial class LegacyForwardDTOValidator: AbstractValidator<LegacyForwardDTO>
    {
        /// <summary>
        /// Initializes the rules of the legacy controller and action names.
        /// </summary>
        public LegacyForwardDTOValidator()
        {
            RuleFor(input => input.LegacyController).Cascade(CascadeMode.Stop).NotEmpty().WithMessage(DioceseMessages.LegacyControllerRequired).MaximumLength(LegacyDioceseLimits.NameMaxLength).WithMessage(DioceseMessages.LegacyEndpointNotAvailable).Matches(NamePattern).WithMessage(DioceseMessages.LegacyEndpointNotAvailable);
            RuleFor(input => input.LegacyAction).Cascade(CascadeMode.Stop).NotEmpty().WithMessage(DioceseMessages.LegacyActionRequired).MaximumLength(LegacyDioceseLimits.NameMaxLength).WithMessage(DioceseMessages.LegacyEndpointNotAvailable).Matches(NamePattern).WithMessage(DioceseMessages.LegacyEndpointNotAvailable);
        }

        /// <summary>Letters and digits only: a legacy controller or action name.</summary>
        [GeneratedRegex("^[A-Za-z0-9]+$")]
        private static partial Regex NamePattern { get; }
    }
}
