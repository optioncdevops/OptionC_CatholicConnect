namespace CatholicConnect.Core.Tests.Support
{
    /// <summary>
    /// Validator of <see cref="SampleDto"/> used to exercise the FluentValidation filter.
    /// </summary>
    public sealed class SampleDtoValidator: AbstractValidator<SampleDto>
    {
        /// <summary>Message of the failed name rule.</summary>
        public const string NameRequired = "Name is required.";

        /// <summary>Message of the failed age rule.</summary>
        public const string AgeInvalid = "Age must be greater than zero.";

        /// <summary>
        /// Initializes the rules: a name is required and the age is positive.
        /// </summary>
        public SampleDtoValidator()
        {
            RuleFor(input => input.Name).NotEmpty().WithMessage(NameRequired);
            RuleFor(input => input.Age).GreaterThan(0).WithMessage(AgeInvalid);
        }
    }

    /// <summary>
    /// Validator of <see cref="OtherDto"/> used to exercise the FluentValidation filter with several arguments.
    /// </summary>
    public sealed class OtherDtoValidator: AbstractValidator<OtherDto>
    {
        /// <summary>Message of the failed code rule.</summary>
        public const string CodeRequired = "Code is required.";

        /// <summary>
        /// Initializes the rules: a code is required.
        /// </summary>
        public OtherDtoValidator()
        {
            RuleFor(input => input.Code).NotEmpty().WithMessage(CodeRequired);
        }
    }
}
