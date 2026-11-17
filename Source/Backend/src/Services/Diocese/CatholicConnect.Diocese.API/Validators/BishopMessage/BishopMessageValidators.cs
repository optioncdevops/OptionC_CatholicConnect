namespace CatholicConnect.Diocese.API.Validators.BishopMessage
{
    /// <summary>
    /// FluentValidation validator for BishopMessageDTO (save): the message required (text must remain after the HTML is sanitised) and within 20,000 characters (rich text).
    /// </summary>
    public class BishopMessageDTOValidator: AbstractValidator<BishopMessageDTO>
    {
        /// <summary>
        /// Declares the rules of the Bishop's Message form.
        /// </summary>
        public BishopMessageDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Message).NotEmpty().WithMessage(DioceseMessages.BishopMessageRequired).Must(message => ConversionHelper.ToSafeRichText(message) is not null).WithMessage(DioceseMessages.BishopMessageRequired).MaximumLength(BishopMessageLimits.MessageMaxLength).WithMessage(DioceseMessages.BishopMessageTooLong);
        }
    }
}
