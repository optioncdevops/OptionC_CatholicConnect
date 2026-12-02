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
    /// FluentValidation validator for StorePaymentAccountDTO (a copy of Donor's): MattMoney's organisation above zero, an Organization Key of at most 200 and an Application Key of at most 64 characters (empty keeps the stored one).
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
            RuleFor(input => input.AppKey).MaximumLength(StorePaymentLimits.AppKeyMaxLength).WithMessage(StorePaymentMessages.AppKeyTooLong);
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
    /// FluentValidation validator for the card or bank account typed on the checkout page: the method, the holder, and for a card the type, a number that fits the type and passes the Luhn
    /// check, an expiry not in the past and the security code; for a bank account the holder type, a 9 digit routing number and an account number of 7 to 17 digits. Nothing here is logged.
    /// </summary>
    public class StorePayMethodDTOValidator: AbstractValidator<StorePayMethodDTO>
    {
        /// <summary>The letters, spaces, apostrophes and hyphens a holder name may have.</summary>
        public const string HolderNamePattern = @"^[\p{L}' \-]+$";

        /// <summary>
        /// Declares the rules of the typed method.
        /// </summary>
        public StorePayMethodDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.MethodType).Must(type => type is StorePaymentLimits.MethodCard or StorePaymentLimits.MethodECheck).WithMessage(StorePaymentMessages.MethodInvalid);
            RuleFor(input => input.HolderFirstName).NotEmpty().WithMessage(StorePaymentMessages.HolderFirstNameRequired).MaximumLength(StorePaymentLimits.HolderNameMaxLength).WithMessage(StorePaymentMessages.HolderNameInvalid).Matches(HolderNamePattern).WithMessage(StorePaymentMessages.HolderNameInvalid);
            RuleFor(input => input.HolderLastName).NotEmpty().WithMessage(StorePaymentMessages.HolderLastNameRequired).MaximumLength(StorePaymentLimits.HolderNameMaxLength).WithMessage(StorePaymentMessages.HolderNameInvalid).Matches(HolderNamePattern).WithMessage(StorePaymentMessages.HolderNameInvalid);

            When(input => input.MethodType == StorePaymentLimits.MethodCard, () =>
            {
                RuleFor(input => input.CardType).NotNull().WithMessage(StorePaymentMessages.CardTypeInvalid).InclusiveBetween(StorePaymentLimits.CardAmex, StorePaymentLimits.CardVisa).WithMessage(StorePaymentMessages.CardTypeInvalid);
                RuleFor(input => input.CardNumber).NotEmpty().WithMessage(StorePaymentMessages.CardNumberInvalid).Must(number => number!.All(char.IsAsciiDigit)).WithMessage(StorePaymentMessages.CardNumberInvalid).Must((input, number) => number!.Length == (input.CardType == StorePaymentLimits.CardAmex ? StorePaymentLimits.CardNumberAmexLength : StorePaymentLimits.CardNumberLength)).WithMessage(StorePaymentMessages.CardNumberInvalid).Must((input, number) => input.CardType switch
                {
                    StorePaymentLimits.CardAmex => number!.StartsWith("34", StringComparison.Ordinal) || number.StartsWith("37", StringComparison.Ordinal),
                    StorePaymentLimits.CardVisa => number!.StartsWith('4'),
                    StorePaymentLimits.CardMasterCard => int.Parse(number![..2], CultureInfo.InvariantCulture) is >= 51 and <= 55 || int.Parse(number[..4], CultureInfo.InvariantCulture) is >= 2221 and <= 2720,
                    StorePaymentLimits.CardDiscover => number!.StartsWith("6011", StringComparison.Ordinal) || number.StartsWith("65", StringComparison.Ordinal) || int.Parse(number[..3], CultureInfo.InvariantCulture) is >= 644 and <= 649,
                    _ => false
                }).WithMessage(StorePaymentMessages.CardNumberTypeMismatch).Must(number => number!.Reverse().Select((digit, index) => index % 2 == 1 ? ((digit - '0') * 2 > 9 ? ((digit - '0') * 2) - 9 : (digit - '0') * 2) : digit - '0').Sum() % 10 == 0).WithMessage(StorePaymentMessages.CardNumberInvalid);
                RuleFor(input => input.ExpirationMonth).NotNull().WithMessage(StorePaymentMessages.CardExpiryInvalid).InclusiveBetween(1, StorePaymentLimits.MonthMax).WithMessage(StorePaymentMessages.CardExpiryInvalid);
                RuleFor(input => input.ExpirationYear).NotNull().WithMessage(StorePaymentMessages.CardExpiryInvalid).LessThanOrEqualTo(StorePaymentLimits.ExpirationYearMax).WithMessage(StorePaymentMessages.CardExpiryInvalid);
                RuleFor(input => input).Must(input => (input.ExpirationYear!.Value * StorePaymentLimits.MonthMax) + input.ExpirationMonth!.Value >= (DateTime.UtcNow.Year * StorePaymentLimits.MonthMax) + DateTime.UtcNow.Month).WithMessage(StorePaymentMessages.CardExpired).OverridePropertyName(nameof(StorePayMethodDTO.ExpirationYear)).When(input => input.ExpirationYear.HasValue && input.ExpirationMonth is >= 1 and <= StorePaymentLimits.MonthMax);
                RuleFor(input => input.Cvv).NotEmpty().WithMessage(StorePaymentMessages.CvvInvalid).Length(StorePaymentLimits.CvvMinLength, StorePaymentLimits.CvvMaxLength).WithMessage(StorePaymentMessages.CvvInvalid).Must(cvv => cvv!.All(char.IsAsciiDigit)).WithMessage(StorePaymentMessages.CvvInvalid);
            });

            When(input => input.MethodType == StorePaymentLimits.MethodECheck, () =>
            {
                RuleFor(input => input.AchHolderType).NotNull().WithMessage(StorePaymentMessages.AchHolderTypeInvalid).Must(type => type is StorePaymentLimits.AchHolderPersonal or StorePaymentLimits.AchHolderBusiness).WithMessage(StorePaymentMessages.AchHolderTypeInvalid);
                RuleFor(input => input.RoutingNumber).NotEmpty().WithMessage(StorePaymentMessages.RoutingNumberInvalid).Length(StorePaymentLimits.RoutingNumberLength).WithMessage(StorePaymentMessages.RoutingNumberInvalid).Must(number => number!.All(char.IsAsciiDigit)).WithMessage(StorePaymentMessages.RoutingNumberInvalid);
                RuleFor(input => input.AccountNumber).NotEmpty().WithMessage(StorePaymentMessages.BankAccountNumberInvalid).Length(StorePaymentLimits.AccountNumberMinLength, StorePaymentLimits.AccountNumberMaxLength).WithMessage(StorePaymentMessages.BankAccountNumberInvalid).Must(number => number!.All(char.IsAsciiDigit)).WithMessage(StorePaymentMessages.BankAccountNumberInvalid);
            });
        }
    }

    /// <summary>
    /// FluentValidation validator for StorePayOrderDTO: an order, a submission key within its column and the typed method.
    /// </summary>
    public class StorePayOrderDTOValidator: AbstractValidator<StorePayOrderDTO>
    {
        /// <summary>
        /// Declares the rules of Pay Order.
        /// </summary>
        public StorePayOrderDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.OrderId).GreaterThan(0).WithMessage(ParishMessages.StoreOrderInvalid);
            RuleFor(input => input.IdempotencyKey).NotEmpty().WithMessage(StorePaymentMessages.KeyRequired)
                .MaximumLength(StoreLimits.IdempotencyKeyMaxLength).WithMessage(StorePaymentMessages.KeyTooLong);
            Include(new StorePayMethodDTOValidator());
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
