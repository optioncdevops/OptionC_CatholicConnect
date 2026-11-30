namespace CatholicConnect.Parish.API.Validators.StorePayment
{
    /// <summary>
    /// FluentValidation validator for StorePaymentSettingDTO: a hold of 5 to 240 minutes.
    /// </summary>
    public class StorePaymentSettingDTOValidator: AbstractValidator<StorePaymentSettingDTO>
    {
        /// <summary>
        /// Declares the rules of the payment settings.
        /// </summary>
        public StorePaymentSettingDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.PaymentHoldMinutes).InclusiveBetween(StorePaymentLimits.HoldMinutesMin, StorePaymentLimits.HoldMinutesMax).WithMessage(StorePaymentMessages.HoldInvalid);
            RuleFor(input => input.AllowPayAtPickup).Equal(false).WithMessage(StorePaymentMessages.PayAtHandoverNotAvailable);
        }
    }

    /// <summary>
    /// FluentValidation validator for StorePaymentAccountDTO: a provider organisation above zero and a merchant key within its length.
    /// </summary>
    public class StorePaymentAccountDTOValidator: AbstractValidator<StorePaymentAccountDTO>
    {
        /// <summary>
        /// Declares the rules of the merchant account.
        /// </summary>
        public StorePaymentAccountDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.ProviderOrganizationId).GreaterThan(0).WithMessage(StorePaymentMessages.OrganizationInvalid);
            RuleFor(input => input.OrgKey).MaximumLength(StorePaymentLimits.OrgKeyMaxLength).WithMessage(StorePaymentMessages.OrgKeyTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for StorePaymentStartDTO: an order and a submission key within its column.
    /// </summary>
    public class StorePaymentStartDTOValidator: AbstractValidator<StorePaymentStartDTO>
    {
        /// <summary>
        /// Declares the rules of the start of a payment.
        /// </summary>
        public StorePaymentStartDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.OrderId).GreaterThan(0).WithMessage(ParishMessages.StoreOrderInvalid);
            RuleFor(input => input.IdempotencyKey).NotEmpty().WithMessage(StorePaymentMessages.KeyRequired)
                .MaximumLength(StoreLimits.IdempotencyKeyMaxLength).WithMessage(StorePaymentMessages.KeyTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for StorePaymentReturnDTO (the hosted-page return): ids in range, a result code 0 to 99, the reference and the total within their length, a time above
    /// zero and a 64-hexadecimal signature. The signature itself and its age are checked by the service.
    /// </summary>
    public class StorePaymentReturnDTOValidator: AbstractValidator<StorePaymentReturnDTO>
    {
        /// <summary>
        /// Declares the rules of a return.
        /// </summary>
        public StorePaymentReturnDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.OrderId).GreaterThan(0).WithMessage(ParishMessages.StoreOrderInvalid);
            RuleFor(input => input.PaymentId).GreaterThan(0).WithMessage(StorePaymentMessages.ReturnValuesInvalid);
            RuleFor(input => input.PartnerUserId).GreaterThan(0).WithMessage(StorePaymentMessages.ReturnValuesInvalid);
            RuleFor(input => input.MMUserId).GreaterThanOrEqualTo(0).WithMessage(StorePaymentMessages.ReturnValuesInvalid);
            RuleFor(input => input.ResultCode).InclusiveBetween(0, StorePaymentLimits.ReturnResultCodeMax).WithMessage(StorePaymentMessages.ReturnValuesInvalid);
            RuleFor(input => input.RefId).MaximumLength(StorePaymentLimits.GatewayReferenceMaxLength).WithMessage(StorePaymentMessages.ReturnValuesInvalid);
            RuleFor(input => input.TotalAmount).MaximumLength(StorePaymentLimits.ReturnAmountMaxLength).WithMessage(StorePaymentMessages.ReturnValuesInvalid);
            RuleFor(input => input.T).GreaterThan(0).WithMessage(StorePaymentMessages.ReturnValuesInvalid);
            RuleFor(input => input.Sig).NotEmpty().WithMessage(StorePaymentMessages.ReturnInvalid)
                .Length(PaymentLimits.SignatureLength).WithMessage(StorePaymentMessages.ReturnInvalid)
                .Must(signature => signature.All(Uri.IsHexDigit)).WithMessage(StorePaymentMessages.ReturnInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for StorePaymentQueryDTO: the paging, search and sort of the base, a sort by date, amount or status, an attempt status of 1 to 9 and a day range that
    /// does not end before it starts.
    /// </summary>
    public class StorePaymentQueryDTOValidator: AbstractValidator<StorePaymentQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the payments queue.
        /// </summary>
        public StorePaymentQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is StorePaymentLimits.SortByDate or StorePaymentLimits.SortByAmount or StorePaymentLimits.SortByStatus)
                .WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.AttemptStatus).InclusiveBetween(StorePaymentLimits.AttemptStatusMin, StorePaymentLimits.AttemptStatusMax).WithMessage(StorePaymentMessages.StatusInvalid).When(input => input.AttemptStatus is not null);
            RuleFor(input => input.DateTo).GreaterThanOrEqualTo(input => input.DateFrom).WithMessage(StorePaymentMessages.DateRangeInvalid).When(input => input.DateFrom is not null && input.DateTo is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StorePaymentIdDTO: an attempt above zero.
    /// </summary>
    public class StorePaymentIdDTOValidator: AbstractValidator<StorePaymentIdDTO>
    {
        /// <summary>
        /// Declares the rule of a payment identifier.
        /// </summary>
        public StorePaymentIdDTOValidator()
        {
            RuleFor(input => input.AttemptId).GreaterThan(0).WithMessage(StorePaymentMessages.AttemptInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for StorePaymentReportQueryDTO: a day range that does not end before it starts.
    /// </summary>
    public class StorePaymentReportQueryDTOValidator: AbstractValidator<StorePaymentReportQueryDTO>
    {
        /// <summary>
        /// Declares the rule of the report days.
        /// </summary>
        public StorePaymentReportQueryDTOValidator()
        {
            RuleFor(input => input.DateTo).GreaterThanOrEqualTo(input => input.DateFrom).WithMessage(StorePaymentMessages.DateRangeInvalid).When(input => input.DateFrom is not null && input.DateTo is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StorePaymentRefundRequestDTO: exactly one of a cancelled order or a return, an amount above zero when given, a reason and a submission key within
    /// their columns.
    /// </summary>
    public class StorePaymentRefundRequestDTOValidator: AbstractValidator<StorePaymentRefundRequestDTO>
    {
        /// <summary>
        /// Declares the rules of a refund request.
        /// </summary>
        public StorePaymentRefundRequestDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input).Must(input => (input.OrderId is > 0) != (input.ReturnId is > 0)).WithMessage(StorePaymentMessages.RefundTargetInvalid);
            RuleFor(input => input.Amount).Must(amount => amount is > 0m and <= StoreLimits.SaleAmountMax).WithMessage(StorePaymentMessages.RefundAmountInvalid).When(input => input.Amount is not null);
            RuleFor(input => input.Reason).NotEmpty().WithMessage(StorePaymentMessages.RefundReasonRequired)
                .MaximumLength(StorePaymentLimits.RefundReasonMaxLength).WithMessage(StorePaymentMessages.RefundReasonTooLong);
            RuleFor(input => input.IdempotencyKey).NotEmpty().WithMessage(StorePaymentMessages.KeyRequired)
                .MaximumLength(StoreLimits.IdempotencyKeyMaxLength).WithMessage(StorePaymentMessages.KeyTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for StorePaymentRefundIdDTO: a refund and a payment above zero.
    /// </summary>
    public class StorePaymentRefundIdDTOValidator: AbstractValidator<StorePaymentRefundIdDTO>
    {
        /// <summary>
        /// Declares the rules of a refund identifier.
        /// </summary>
        public StorePaymentRefundIdDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.RefundId).GreaterThan(0).WithMessage(StorePaymentMessages.RefundInvalid);
            RuleFor(input => input.AttemptId).GreaterThan(0).WithMessage(StorePaymentMessages.AttemptInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for StorePaymentRefundDoneDTO: a refund above zero and a reference within its column.
    /// </summary>
    public class StorePaymentRefundDoneDTOValidator: AbstractValidator<StorePaymentRefundDoneDTO>
    {
        /// <summary>
        /// Declares the rules of closing a refund by hand.
        /// </summary>
        public StorePaymentRefundDoneDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.RefundId).GreaterThan(0).WithMessage(StorePaymentMessages.RefundInvalid);
            RuleFor(input => input.GatewayRefundReference).NotEmpty().WithMessage(StorePaymentMessages.RefundReferenceRequired)
                .MaximumLength(StorePaymentLimits.GatewayReferenceMaxLength).WithMessage(StorePaymentMessages.RefundReferenceTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for StorePaymentCallbackDTO (the provider's callback): a reference within its column, a payment above zero, a status of 0 to 7, an amount that is not
    /// negative, and the failure text and event key within their length.
    /// </summary>
    public class StorePaymentCallbackDTOValidator: AbstractValidator<StorePaymentCallbackDTO>
    {
        /// <summary>
        /// Declares the rules of a callback.
        /// </summary>
        public StorePaymentCallbackDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.ProviderReference).NotEmpty().WithMessage(StorePaymentMessages.CallbackInvalid)
                .MaximumLength(StorePaymentLimits.GatewayReferenceMaxLength).WithMessage(StorePaymentMessages.CallbackInvalid);
            RuleFor(input => input.PaymentId).GreaterThan(0).WithMessage(StorePaymentMessages.CallbackInvalid);
            RuleFor(input => input.PartnerUserId).GreaterThanOrEqualTo(0).WithMessage(StorePaymentMessages.CallbackInvalid);
            RuleFor(input => input.PaymentStatusId).InclusiveBetween(StorePaymentLimits.GatewayStatusMin, StorePaymentLimits.GatewayStatusMax).WithMessage(StorePaymentMessages.CallbackInvalid);
            RuleFor(input => input.FailedReason).MaximumLength(StorePaymentLimits.FailedReasonMaxLength).WithMessage(StorePaymentMessages.CallbackInvalid);
            RuleFor(input => input.EventKey).MaximumLength(StorePaymentLimits.EventKeyMaxLength).WithMessage(StorePaymentMessages.CallbackInvalid);
            RuleFor(input => input.Amount).GreaterThanOrEqualTo(0m).WithMessage(StorePaymentMessages.CallbackInvalid).When(input => input.Amount is not null);
        }
    }
}
