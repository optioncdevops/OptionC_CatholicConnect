namespace CatholicConnect.Donor.API.Validators.InHand
{
    /// <summary>
    /// FluentValidation validator for InHandCreateDTO (the In Hand Cash/Gift/Check form, PHASE.md 1.1 and 2.2). The money and quantity rules of
    /// the legacy form are checked on the server (defect 27): cash and cheque amounts 1.00 to 99,999,999.99, gift estimates from 0.00, two
    /// decimals, quantities 1 to 9,999, cheque number 1 to 20 digits, account number 1 to 17 digits, cheque date not before today (the legacy
    /// picker), description 500. The references (donor, group, member, event, category, items) are checked by the procedure.
    /// </summary>
    public class InHandCreateDTOValidator: AbstractValidator<InHandCreateDTO>
    {
        /// <summary>
        /// Declares the rules of an in-hand donation.
        /// </summary>
        public InHandCreateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;

            // the donor
            When(input => !input.IsNewDonor, () =>
            {
                RuleFor(input => input.DonorTypeId).Must(type => type is DonationLimits.DonorTypeIndividual or DonationLimits.DonorTypeGroup).WithMessage(DonorMessages.DonorTypeInvalid);
                RuleFor(input => input.GroupId).NotNull().WithMessage(DonorMessages.GroupRequired).GreaterThan(0).WithMessage(DonorMessages.GroupRequired).When(input => input.DonorTypeId == DonationLimits.DonorTypeGroup);
                RuleFor(input => input.DonorId).NotNull().WithMessage(DonorMessages.DonorRequired).GreaterThan(0).WithMessage(DonorMessages.DonorRequired);
            });
            When(input => input.IsNewDonor, () =>
            {
                RuleFor(input => input.FirstName).Must(text => !string.IsNullOrWhiteSpace(text)).WithMessage(DonorMessages.FirstNameRequired).Must(text => text!.Trim().Length <= AuthenticationLimits.NameMaxLength).WithMessage(DonorMessages.FirstNameTooLong).Matches(AuthenticationLimits.NoDigitsPattern).WithMessage(DonorMessages.FirstNameNoDigits);
                RuleFor(input => input.LastName).Must(text => !string.IsNullOrWhiteSpace(text)).WithMessage(DonorMessages.LastNameRequired).Must(text => text!.Trim().Length <= AuthenticationLimits.NameMaxLength).WithMessage(DonorMessages.LastNameTooLong).Matches(AuthenticationLimits.NoDigitsPattern).WithMessage(DonorMessages.LastNameNoDigits);
                RuleFor(input => input.Email).NotEmpty().WithMessage(DonorMessages.EmailRequired).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(DonorMessages.EmailTooLong).Matches(AuthenticationLimits.EmailPattern).WithMessage(DonorMessages.EmailInvalid);
                RuleFor(input => input.PhoneNumber).Must(text => !string.IsNullOrWhiteSpace(text)).WithMessage(DonorMessages.PhoneNumberRequired).Matches(ProfileLimits.PhonePattern).WithMessage(DonorMessages.PhoneNumberInvalid);
            });

            // the purpose
            RuleFor(input => input.EventId).NotNull().WithMessage(DonorMessages.EventRequired).GreaterThan(0).WithMessage(DonorMessages.EventRequired).When(input => !input.IsOrgDonation);
            RuleFor(input => input.CategoryId).NotNull().WithMessage(DonorMessages.CategoryRequired).NotEqual(0).WithMessage(DonorMessages.CategoryRequired).When(input => input.IsOrgDonation);

            // the donation
            RuleFor(input => input.DonationTypeId).InclusiveBetween(DonationLimits.DonationTypeCash, DonationLimits.DonationTypeCheque).WithMessage(DonorMessages.DonationTypeInvalid);
            RuleFor(input => input.Amount).NotNull().WithMessage(DonorMessages.AmountRange).InclusiveBetween(DonationLimits.AmountMin, DonationLimits.AmountMax).WithMessage(DonorMessages.AmountRange).Must(HasTwoDecimals).WithMessage(DonorMessages.AmountDecimals).When(input => input.DonationTypeId is DonationLimits.DonationTypeCash or DonationLimits.DonationTypeCheque);

            // a cheque
            When(input => input.DonationTypeId == DonationLimits.DonationTypeCheque, () =>
            {
                RuleFor(input => input.ChequeNumber).NotNull().WithMessage(DonorMessages.ChequeNumberInvalid).Matches(DonationLimits.ChequeNumberPattern).WithMessage(DonorMessages.ChequeNumberInvalid);
                RuleFor(input => input.AccountNumber).NotNull().WithMessage(DonorMessages.AccountNumberInvalid).Matches(DonationLimits.AccountNumberPattern).WithMessage(DonorMessages.AccountNumberInvalid);
                RuleFor(input => input.ChequeDate).NotNull().WithMessage(DonorMessages.ChequeDateRequired).Must(date => date!.Value.Date >= DateTime.Today).WithMessage(DonorMessages.ChequeDateInPast);
            });

            // a gift: item lines, or a free-text gift
            When(input => input.DonationTypeId == DonationLimits.DonationTypeGift && input.Lines is { Count: > 0 }, () =>
            {
                RuleFor(input => input.Lines).Must(lines => lines.Count <= DonationLimits.LinesMax).WithMessage(DonorMessages.InKindLinesTooMany).Must(lines => lines.Select(line => line.ItemId).Distinct().Count() == lines.Count).WithMessage(DonorMessages.InKindLinesDuplicate);
                RuleForEach(input => input.Lines).SetValidator(new InKindLineDTOValidator());
            });
            When(input => input.DonationTypeId == DonationLimits.DonationTypeGift && (input.Lines is null || input.Lines.Count == 0), () =>
            {
                RuleFor(input => input.GiftType).Must(text => !string.IsNullOrWhiteSpace(text)).WithMessage(DonorMessages.GiftTypeRequired).Must(text => text!.Trim().Length <= DonationLimits.GiftTypeMaxLength).WithMessage(DonorMessages.GiftTypeTooLong);
                RuleFor(input => input.GiftQuantity).NotNull().WithMessage(DonorMessages.QuantityRange).InclusiveBetween(DonationLimits.QuantityMin, DonationLimits.QuantityMax).WithMessage(DonorMessages.QuantityRange);
                RuleFor(input => input.Amount).NotNull().WithMessage(DonorMessages.EstimateRange).InclusiveBetween(DonationLimits.EstimateMin, DonationLimits.AmountMax).WithMessage(DonorMessages.EstimateRange).Must(HasTwoDecimals).WithMessage(DonorMessages.AmountDecimals);
            });

            RuleFor(input => input.Description).Must(text => text!.Trim().Length <= DonationLimits.DescriptionMaxLength).WithMessage(DonorMessages.InHandDescriptionTooLong).When(input => input.Description is not null);
        }

        /// <summary>
        /// Whether an amount has at most two decimals.
        /// </summary>
        /// <param name="amount">The amount.</param>
        /// <returns>True when it has at most two decimals.</returns>
        internal static bool HasTwoDecimals(decimal? amount)
        {
            return amount is null || decimal.Round(amount.Value, DonationLimits.MoneyDecimals) == amount.Value;
        }
    }

    /// <summary>
    /// FluentValidation validator for InKindLineDTO: an item id, a quantity 1 to 9,999 and an estimate 0.00 to 99,999,999.99 with two decimals.
    /// </summary>
    public class InKindLineDTOValidator: AbstractValidator<InKindLineDTO>
    {
        /// <summary>
        /// Declares the rules of an item line.
        /// </summary>
        public InKindLineDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(line => line.ItemId).GreaterThan(0).WithMessage(DonorMessages.ItemInvalid);
            RuleFor(line => line.Quantity).InclusiveBetween(DonationLimits.QuantityMin, DonationLimits.QuantityMax).WithMessage(DonorMessages.QuantityRange);
            RuleFor(line => line.EstimatedAmount).InclusiveBetween(DonationLimits.EstimateMin, DonationLimits.AmountMax).WithMessage(DonorMessages.EstimateRange).Must(amount => InHandCreateDTOValidator.HasTwoDecimals(amount)).WithMessage(DonorMessages.AmountDecimals);
        }
    }
}
