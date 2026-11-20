namespace CatholicConnect.Donor.API.Validators.Payment
{
    /// <summary>
    /// FluentValidation validator for PaymentCallbackDTO (a signed provider callback; the legacy api/UpdatePaymentStatus accepted any status): the
    /// provider reference required and at most 100 characters, a status a provider may send (0 to 6, never 7), the reason at most 250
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
            RuleFor(input => input.PaymentId).GreaterThanOrEqualTo(0).WithMessage(DonorMessages.PaymentCallbackIdsInvalid);
            RuleFor(input => input.PartnerUserId).GreaterThanOrEqualTo(0).WithMessage(DonorMessages.PaymentCallbackIdsInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for PaymentOrganizationSettingsDTO (the signed MattMoney settings push, contract 6): both ids above 0. It runs
    /// after PaymentSignatureFilter.
    /// </summary>
    public class PaymentOrganizationSettingsDTOValidator: AbstractValidator<PaymentOrganizationSettingsDTO>
    {
        /// <summary>
        /// Declares the rules of a settings push.
        /// </summary>
        public PaymentOrganizationSettingsDTOValidator()
        {
            RuleFor(input => input.PartnerOrganizationId).GreaterThan(0).WithMessage(DonorMessages.OrganizationRequired);
            RuleFor(input => input.MMOrganizationId).GreaterThan(0).WithMessage(DonorMessages.ProviderOrganizationRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for PaymentAccountSetupDTO (the account set-up page): an organisation id above 0.
    /// </summary>
    public class PaymentAccountSetupDTOValidator: AbstractValidator<PaymentAccountSetupDTO>
    {
        /// <summary>
        /// Declares the rule of an account set-up.
        /// </summary>
        public PaymentAccountSetupDTOValidator()
        {
            RuleFor(input => input.OrganizationId).GreaterThan(0).WithMessage(DonorMessages.OrganizationRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for PaymentOrganizationRegisterDTO (the SuperAdmin registration): an organisation id above 0.
    /// </summary>
    public class PaymentOrganizationRegisterDTOValidator: AbstractValidator<PaymentOrganizationRegisterDTO>
    {
        /// <summary>
        /// Declares the rule of a registration.
        /// </summary>
        public PaymentOrganizationRegisterDTOValidator()
        {
            RuleFor(input => input.OrganizationId).GreaterThan(0).WithMessage(DonorMessages.OrganizationRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for PaymentReturnDTO (the hosted-page return, contract 2): ids not negative, a result code 0 to 2, the
    /// reference at most 100 and the total at most 20 characters, a time above 0 and a 64-hexadecimal signature. The signature itself and its age
    /// are checked by the service (IPaymentGateway.VerifyReturn).
    /// </summary>
    public class PaymentReturnDTOValidator: AbstractValidator<PaymentReturnDTO>
    {
        /// <summary>
        /// Declares the rules of a return.
        /// </summary>
        public PaymentReturnDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.PaymentId).GreaterThanOrEqualTo(0).WithMessage(DonorMessages.PaymentReturnIdInvalid);
            RuleFor(input => input.MMUserId).GreaterThanOrEqualTo(0).WithMessage(DonorMessages.PaymentReturnIdInvalid);
            RuleFor(input => input.PartnerUserId).GreaterThan(0).WithMessage(DonorMessages.PaymentReturnPartnerRequired);
            RuleFor(input => input.ResultCode).InclusiveBetween(0, PaymentLimits.ResultCodeMax).WithMessage(DonorMessages.PaymentReturnResultInvalid);
            RuleFor(input => input.RefId).MaximumLength(PaymentLimits.ProviderReferenceMaxLength).WithMessage(DonorMessages.ProviderReferenceTooLong);
            RuleFor(input => input.TotalAmount).MaximumLength(PaymentLimits.ReturnAmountMaxLength).WithMessage(DonorMessages.PaymentReturnAmountTooLong);
            RuleFor(input => input.T).GreaterThan(0).WithMessage(DonorMessages.PaymentReturnTimeRequired);
            RuleFor(input => input.Sig).NotEmpty().WithMessage(DonorMessages.PaymentReturnSignatureInvalid).Length(PaymentLimits.SignatureLength).WithMessage(DonorMessages.PaymentReturnSignatureInvalid).Must(sig => sig.All(Uri.IsHexDigit)).WithMessage(DonorMessages.PaymentReturnSignatureInvalid);
        }
    }
}
