namespace CatholicConnect.Event.API.Validators.PublicEvent
{
    /// <summary>
    /// FluentValidation validator for PledgeDTO, the body of the anonymous Donate Now action. Every text is checked for length and for the characters it may hold (names: letters,
    /// spaces, apostrophes, hyphens and periods; message: no angle brackets, so no markup or script is stored); the amount for its range and decimals. The validator is authoritative:
    /// nothing else of the request is trusted, and the procedure reads the event's own state.
    /// </summary>
    public class PledgeDTOValidator: AbstractValidator<PledgeDTO>
    {
        /// <summary>
        /// Builds the pledge rules.
        /// </summary>
        public PledgeDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(EventMessages.PledgeEventRequired);
            RuleFor(input => input.FirstName).NotEmpty().WithMessage(EventMessages.PledgeFirstNameInvalid).Must(name => name.Trim().Length <= PledgeLimits.NameMaxLength).WithMessage(EventMessages.PledgeFirstNameInvalid).Matches(PledgeLimits.NamePattern).WithMessage(EventMessages.PledgeFirstNameInvalid);
            RuleFor(input => input.LastName).NotEmpty().WithMessage(EventMessages.PledgeLastNameInvalid).Must(name => name.Trim().Length <= PledgeLimits.NameMaxLength).WithMessage(EventMessages.PledgeLastNameInvalid).Matches(PledgeLimits.NamePattern).WithMessage(EventMessages.PledgeLastNameInvalid);
            RuleFor(input => input.Email).NotEmpty().WithMessage(EventMessages.PledgeEmailInvalid).Must(email => email.Trim().Length <= PledgeLimits.EmailMaxLength).WithMessage(EventMessages.PledgeEmailInvalid).Matches(InvitationLimits.EmailPattern).WithMessage(EventMessages.PledgeEmailInvalid);
            RuleFor(input => input.Amount).InclusiveBetween(PledgeLimits.AmountMin, PledgeLimits.AmountMax).WithMessage(EventMessages.PledgeAmountInvalid).PrecisionScale(18, PledgeLimits.AmountScale, true).WithMessage(EventMessages.PledgeAmountInvalid);
            RuleFor(input => input.Message).Must(message => message!.Trim().Length <= PledgeLimits.MessageMaxLength).WithMessage(EventMessages.PledgeMessageInvalid).Matches(PledgeLimits.MessagePattern).WithMessage(EventMessages.PledgeMessageInvalid).When(input => !string.IsNullOrWhiteSpace(input.Message));
        }
    }
}
