namespace CatholicConnect.Donor.API.Validators.Payment
{
    /// <summary>
    /// FluentValidation validator for PaymentCallbackDTO (a signed provider callback; the legacy api/UpdatePaymentStatus accepted any status): the
    /// provider reference required and at most 100 characters, a status a provider may send (0, 1, 2, 3, 5 or 6), the reason at most 250
    /// characters. It runs after PaymentSignatureFilter: an unsigned call is refused with 401 before its body is read.
    /// </summary>
    public class PaymentCallbackDTOValidator: AbstractValidator<PaymentCallbackDTO>
    {
        /// <summary>
        /// Declares the rules of a callback.
        /// </summary>
        public PaymentCallbackDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.ProviderReference).NotEmpty().WithMessage(DonorMessages.ProviderReferenceRequired).MaximumLength(PaymentLimits.ProviderReferenceMaxLength).WithMessage(DonorMessages.ProviderReferenceTooLong);
            RuleFor(input => input.PaymentStatusId).Must(status => PaymentLimits.CallbackStatuses.Contains(status)).WithMessage(DonorMessages.PaymentStatusInvalid);
            RuleFor(input => input.FailedReason).MaximumLength(PaymentLimits.FailedReasonMaxLength).WithMessage(DonorMessages.FailedReasonTooLong);
        }
    }
}
