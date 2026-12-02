namespace CatholicConnect.Donor.API.Validators.Payment
{
    /// <summary>
    /// FluentValidation validator for PaymentSettingsDTO (Payment Settings, Admin): MattMoney's organisation id above 0 and an OrgKey of at most
    /// 200 characters (empty keeps the stored one). That MattMoney accepts the key is checked by the service.
    /// </summary>
    public class PaymentSettingsDTOValidator: AbstractValidator<PaymentSettingsDTO>
    {
        /// <summary>
        /// Declares the rules of the Payment Settings.
        /// </summary>
        public PaymentSettingsDTOValidator()
        {
            RuleFor(input => input.ProviderOrganizationId).GreaterThan(0).WithMessage(DonorMessages.ProviderOrganizationRequired);
            RuleFor(input => input.OrgKey).MaximumLength(PaymentLimits.OrgKeyMaxLength).WithMessage(DonorMessages.OrgKeyTooLong);
            RuleFor(input => input.AppKey).MaximumLength(PaymentLimits.AppKeyMaxLength).WithMessage(DonorMessages.AppKeyTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for PaymentMethodQueryDTO (the list of saved methods): an organisation above 0.
    /// </summary>
    public class PaymentMethodQueryDTOValidator: AbstractValidator<PaymentMethodQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public PaymentMethodQueryDTOValidator()
        {
            RuleFor(input => input.OrganizationId).GreaterThan(0).WithMessage(DonorMessages.OrganizationRequired);
        }
    }

    /// <summary>
    /// FluentValidation rules of a card or bank account as typed, without its organisation (shared by Add and by the new method of Make Donation,
    /// whose organisation the server sets). MattMoney's own rules (contract v3 section 1): the type 1 Card or 2 eCheck; holder first and last name
    /// required, at most 32 letters, spaces, apostrophes or hyphens. A card: type 1 to 4, digits only, 15 for American Express and 16 for the
    /// others, the first digits of its type (Amex 34 / 37, Visa 4, MasterCard 51-55 or 2221-2720, Discover 6011 / 65 / 644-649) and, added by
    /// Donor, the Luhn check digit; expiry month 1 to 12, year up to 2099, not before the current month; CVV 3 or 4 digits. A bank account: holder
    /// type 0 Personal or 1 Business, routing number 9 digits, account number 7 to 17 digits.
    /// </summary>
    public class PaymentMethodFieldsValidator: AbstractValidator<PaymentMethodAddDTO>
    {
        /// <summary>The characters a holder name may contain (letters, space, apostrophe, hyphen), as MattMoney's form.</summary>
        public const string HolderNamePattern = @"^[\p{L}' \-]+$";

        /// <summary>
        /// Declares the rules of the typed fields.
        /// </summary>
        public PaymentMethodFieldsValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.MethodType).Must(type => type is PaymentLimits.MethodCard or PaymentLimits.MethodECheck).WithMessage(DonorMessages.PaymentMethodTypeInvalid);
            RuleFor(input => input.HolderFirstName).NotEmpty().WithMessage(DonorMessages.HolderFirstNameRequired).MaximumLength(PaymentLimits.HolderNameMaxLength).WithMessage(DonorMessages.HolderNameInvalid).Matches(HolderNamePattern).WithMessage(DonorMessages.HolderNameInvalid);
            RuleFor(input => input.HolderLastName).NotEmpty().WithMessage(DonorMessages.HolderLastNameRequired).MaximumLength(PaymentLimits.HolderNameMaxLength).WithMessage(DonorMessages.HolderNameInvalid).Matches(HolderNamePattern).WithMessage(DonorMessages.HolderNameInvalid);

            When(input => input.MethodType == PaymentLimits.MethodCard, () =>
            {
                RuleFor(input => input.CardType).NotNull().WithMessage(DonorMessages.CardTypeInvalid).InclusiveBetween(PaymentLimits.CardAmex, PaymentLimits.CardVisa).WithMessage(DonorMessages.CardTypeInvalid);
                RuleFor(input => input.CardNumber).NotEmpty().WithMessage(DonorMessages.CardNumberInvalid).Must(number => number!.All(char.IsAsciiDigit)).WithMessage(DonorMessages.CardNumberInvalid).Must((input, number) => number!.Length == (input.CardType == PaymentLimits.CardAmex ? PaymentLimits.CardNumberAmexLength : PaymentLimits.CardNumberLength)).WithMessage(DonorMessages.CardNumberInvalid).Must((input, number) => input.CardType switch
                {
                    PaymentLimits.CardAmex => number!.StartsWith("34", StringComparison.Ordinal) || number.StartsWith("37", StringComparison.Ordinal),
                    PaymentLimits.CardVisa => number!.StartsWith('4'),
                    PaymentLimits.CardMasterCard => int.Parse(number![..2], CultureInfo.InvariantCulture) is >= 51 and <= 55 || int.Parse(number[..4], CultureInfo.InvariantCulture) is >= 2221 and <= 2720,
                    PaymentLimits.CardDiscover => number!.StartsWith("6011", StringComparison.Ordinal) || number.StartsWith("65", StringComparison.Ordinal) || int.Parse(number[..3], CultureInfo.InvariantCulture) is >= 644 and <= 649,
                    _ => false
                }).WithMessage(DonorMessages.CardNumberTypeMismatch).Must(number => number!.Reverse().Select((digit, index) => index % 2 == 1 ? ((digit - '0') * 2 > 9 ? ((digit - '0') * 2) - 9 : (digit - '0') * 2) : digit - '0').Sum() % 10 == 0).WithMessage(DonorMessages.CardNumberInvalid);
                RuleFor(input => input.ExpirationMonth).NotNull().WithMessage(DonorMessages.CardExpiryInvalid).InclusiveBetween(1, PaymentLimits.MonthMax).WithMessage(DonorMessages.CardExpiryInvalid);
                RuleFor(input => input.ExpirationYear).NotNull().WithMessage(DonorMessages.CardExpiryInvalid).LessThanOrEqualTo(PaymentLimits.ExpirationYearMax).WithMessage(DonorMessages.CardExpiryInvalid);
                RuleFor(input => input).Must(input => (input.ExpirationYear!.Value * PaymentLimits.MonthMax) + input.ExpirationMonth!.Value >= (DateTime.UtcNow.Year * PaymentLimits.MonthMax) + DateTime.UtcNow.Month).WithMessage(DonorMessages.CardExpired).OverridePropertyName(nameof(PaymentMethodAddDTO.ExpirationYear)).When(input => input.ExpirationYear.HasValue && input.ExpirationMonth is >= 1 and <= PaymentLimits.MonthMax);
                RuleFor(input => input.Cvv).NotEmpty().WithMessage(DonorMessages.CvvInvalid).Length(PaymentLimits.CvvMinLength, PaymentLimits.CvvMaxLength).WithMessage(DonorMessages.CvvInvalid).Must(cvv => cvv!.All(char.IsAsciiDigit)).WithMessage(DonorMessages.CvvInvalid);
            });

            When(input => input.MethodType == PaymentLimits.MethodECheck, () =>
            {
                RuleFor(input => input.AchHolderType).NotNull().WithMessage(DonorMessages.AchHolderTypeInvalid).Must(type => type is PaymentLimits.AchHolderPersonal or PaymentLimits.AchHolderBusiness).WithMessage(DonorMessages.AchHolderTypeInvalid);
                RuleFor(input => input.RoutingNumber).NotEmpty().WithMessage(DonorMessages.RoutingNumberInvalid).Length(PaymentLimits.RoutingNumberLength).WithMessage(DonorMessages.RoutingNumberInvalid).Must(number => number!.All(char.IsAsciiDigit)).WithMessage(DonorMessages.RoutingNumberInvalid);
                RuleFor(input => input.AccountNumber).NotEmpty().WithMessage(DonorMessages.BankAccountNumberInvalid).Length(PaymentLimits.AccountNumberMinLength, PaymentLimits.AccountNumberMaxLength).WithMessage(DonorMessages.BankAccountNumberInvalid).Must(number => number!.All(char.IsAsciiDigit)).WithMessage(DonorMessages.BankAccountNumberInvalid);
            });
        }
    }

    /// <summary>
    /// FluentValidation validator for PaymentMethodAddDTO (Add on My Payment Methods): an organisation above 0 and the rules of
    /// PaymentMethodFieldsValidator. That the donor is its member and that it takes the type are checked by the procedure and the service.
    /// </summary>
    public class PaymentMethodAddDTOValidator: AbstractValidator<PaymentMethodAddDTO>
    {
        /// <summary>
        /// Declares the rules of an Add.
        /// </summary>
        public PaymentMethodAddDTOValidator()
        {
            RuleFor(input => input.OrganizationId).GreaterThan(0).WithMessage(DonorMessages.OrganizationRequired);
            Include(new PaymentMethodFieldsValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for PaymentMethodKeyDTO (Make Primary, Delete): a method above 0. That it is the caller's is checked by the procedure.
    /// </summary>
    public class PaymentMethodKeyDTOValidator: AbstractValidator<PaymentMethodKeyDTO>
    {
        /// <summary>
        /// Declares the rules of the key.
        /// </summary>
        public PaymentMethodKeyDTOValidator()
        {
            RuleFor(input => input.PaymentMethodId).GreaterThan(0).WithMessage(DonorMessages.PaymentMethodIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for PaymentChoiceDTO (the payment of Make Donation): exactly one of a saved method above 0 and a new method, and
    /// the rules of PaymentMethodFieldsValidator for a new one.
    /// </summary>
    public class PaymentChoiceDTOValidator: AbstractValidator<PaymentChoiceDTO>
    {
        /// <summary>
        /// Declares the rules of the choice.
        /// </summary>
        public PaymentChoiceDTOValidator()
        {
            RuleFor(input => input).Must(input => (input.PaymentMethodId is > 0) ^ (input.NewPaymentMethod is not null)).WithMessage(DonorMessages.PaymentMethodChoiceRequired).OverridePropertyName(nameof(PaymentChoiceDTO.PaymentMethodId));
            RuleFor(input => input.NewPaymentMethod!).SetValidator(new PaymentMethodFieldsValidator()).When(input => input.NewPaymentMethod is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for PaymentReversalKeyDTO (Void, Refund): a donation above 0. That it is of the Admin's organisation is checked
    /// by the procedure.
    /// </summary>
    public class PaymentReversalKeyDTOValidator: AbstractValidator<PaymentReversalKeyDTO>
    {
        /// <summary>
        /// Declares the rules of the key.
        /// </summary>
        public PaymentReversalKeyDTOValidator()
        {
            RuleFor(input => input.DonationId).GreaterThan(0).WithMessage(DonorMessages.ReversalDonationRequired);
        }
    }
}
