namespace CatholicConnect.Parish.API.Validators.PastorMessage
{
    /// <summary>
    /// FluentValidation validator for PastorMessageDTO: the message required and within the request bound (P56: plain text).
    /// </summary>
    public class PastorMessageDTOValidator: AbstractValidator<PastorMessageDTO>
    {
        /// <summary>
        /// Declares the rules of the Pastor Message form.
        /// </summary>
        public PastorMessageDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Message).NotEmpty().WithMessage(ParishMessages.PastorMessageRequired).Must(message => ConversionHelper.ToSafeRichText(message) is not null).WithMessage(ParishMessages.PastorMessageRequired).MaximumLength(PastorMessageLimits.MessageMaxLength).WithMessage(ParishMessages.PastorMessageTooLong);
        }
    }
}
