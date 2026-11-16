namespace CatholicConnect.Diocese.API.Validators.BishopMessage
{
    /// <summary>
    /// FluentValidation validator for BishopMessageDTO (save): the message required and within 4,000 characters (the legacy page required it).
    /// </summary>
    public class BishopMessageDTOValidator: AbstractValidator<BishopMessageDTO>
    {
        /// <summary>
        /// Declares the rules of the Bishop's Message form.
        /// </summary>
        public BishopMessageDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Message).NotEmpty().WithMessage(DioceseMessages.BishopMessageRequired).MaximumLength(BishopMessageLimits.MessageMaxLength).WithMessage(DioceseMessages.BishopMessageTooLong);
        }
    }
}
