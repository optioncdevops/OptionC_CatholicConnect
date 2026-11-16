namespace CatholicConnect.Event.API.Validators.Discount
{
    /// <summary>
    /// FluentValidation validator for DiscountDTO (add and update): the ticket, the code (1 to 30 letters, digits, hyphens or underscores), the offer type (1 Buy X
    /// Get Y Free, 2 Reduction, 3 Percentage) and the fields of that type (offer 1: buy and get 1 to 99; offer 2: a value above 0 and at most 999,999.99; offer 3: a
    /// percentage above 0 and at most 100; offers 2 and 3: the tickets it applies to, with the numbers "1,2,5" or the range "1-10" in order), the validity dates
    /// (yyyy-MM-dd, the end not before the start) and the usage limit (1 to 99,999). The fields of the other offer types are not checked (the procedure stores them
    /// empty). Whether the ticket is the event's, the code is free, the reduction is below the price, the numbers fit the quantity and do not meet another discount
    /// are business rules of the procedure.
    /// </summary>
    public class DiscountDTOValidator: AbstractValidator<DiscountDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public DiscountDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.TicketId).GreaterThan(0).WithMessage(EventMessages.DiscountTicketRequired);
            RuleFor(input => input.Code).NotEmpty().WithMessage(EventMessages.DiscountCodeRequired).MaximumLength(DiscountLimits.CodeMaxLength).WithMessage(EventMessages.DiscountCodeTooLong).Matches(DiscountLimits.CodePattern).WithMessage(EventMessages.DiscountCodeInvalid);
            RuleFor(input => input.OfferType).InclusiveBetween(DiscountLimits.OfferBuyGet, DiscountLimits.OfferPercent).WithMessage(EventMessages.DiscountOfferTypeInvalid);
            RuleFor(input => input.BuyQuantity).NotNull().WithMessage(EventMessages.DiscountBuyGetInvalid).InclusiveBetween(DiscountLimits.BuyGetMin, DiscountLimits.BuyGetMax).WithMessage(EventMessages.DiscountBuyGetInvalid).When(input => input.OfferType == DiscountLimits.OfferBuyGet);
            RuleFor(input => input.GetQuantity).NotNull().WithMessage(EventMessages.DiscountBuyGetInvalid).InclusiveBetween(DiscountLimits.BuyGetMin, DiscountLimits.BuyGetMax).WithMessage(EventMessages.DiscountBuyGetInvalid).When(input => input.OfferType == DiscountLimits.OfferBuyGet);
            RuleFor(input => input.Value).NotNull().WithMessage(EventMessages.DiscountAmountInvalid).GreaterThan(0).WithMessage(EventMessages.DiscountAmountInvalid).LessThanOrEqualTo(DiscountLimits.AmountMax).WithMessage(EventMessages.DiscountAmountInvalid).When(input => input.OfferType == DiscountLimits.OfferAmount);
            RuleFor(input => input.Value).NotNull().WithMessage(EventMessages.DiscountPercentInvalid).GreaterThan(0).WithMessage(EventMessages.DiscountPercentInvalid).LessThanOrEqualTo(DiscountLimits.PercentMax).WithMessage(EventMessages.DiscountPercentInvalid).When(input => input.OfferType == DiscountLimits.OfferPercent);
            RuleFor(input => input.AppliesTo).NotNull().WithMessage(EventMessages.DiscountAppliesToInvalid).InclusiveBetween(DiscountLimits.AppliesAll, DiscountLimits.AppliesRange).WithMessage(EventMessages.DiscountAppliesToInvalid).When(input => input.OfferType is DiscountLimits.OfferAmount or DiscountLimits.OfferPercent);
            RuleFor(input => input.TicketNumbers).NotEmpty().WithMessage(EventMessages.DiscountNumbersInvalid).MaximumLength(DiscountLimits.TicketNumbersMaxLength).WithMessage(EventMessages.DiscountNumbersTooLong).Matches(DiscountLimits.TicketNumbersPattern).WithMessage(EventMessages.DiscountNumbersInvalid).When(input => (input.OfferType is DiscountLimits.OfferAmount or DiscountLimits.OfferPercent) && input.AppliesTo == DiscountLimits.AppliesSpecific);
            RuleFor(input => input.TicketNumbers).NotEmpty().WithMessage(EventMessages.DiscountRangeInvalid).MaximumLength(DiscountLimits.TicketNumbersMaxLength).WithMessage(EventMessages.DiscountNumbersTooLong).Matches(DiscountLimits.TicketRangePattern).WithMessage(EventMessages.DiscountRangeInvalid).Must(range => ConversionHelper.ToInt32(range.Split('-')[0]) <= ConversionHelper.ToInt32(range.Split('-')[1])).WithMessage(EventMessages.DiscountRangeInvalid).When(input => (input.OfferType is DiscountLimits.OfferAmount or DiscountLimits.OfferPercent) && input.AppliesTo == DiscountLimits.AppliesRange);
            RuleFor(input => input.ValidFrom).Must(date => ConversionHelper.ToDateOnlyNull(date, EventLimits.DateFormat) is not null).WithMessage(EventMessages.DiscountValidFromInvalid).When(input => !string.IsNullOrEmpty(input.ValidFrom));
            RuleFor(input => input.ValidTo).Must(date => ConversionHelper.ToDateOnlyNull(date, EventLimits.DateFormat) is not null).WithMessage(EventMessages.DiscountValidToInvalid).When(input => !string.IsNullOrEmpty(input.ValidTo));
            RuleFor(input => input).Must(input => ConversionHelper.ToDateOnlyNull(input.ValidTo, EventLimits.DateFormat) >= ConversionHelper.ToDateOnlyNull(input.ValidFrom, EventLimits.DateFormat)).WithMessage(EventMessages.DiscountValidToBeforeFrom).OverridePropertyName(nameof(DiscountDTO.ValidTo)).When(input => ConversionHelper.ToDateOnlyNull(input.ValidFrom, EventLimits.DateFormat) is not null && ConversionHelper.ToDateOnlyNull(input.ValidTo, EventLimits.DateFormat) is not null);
            RuleFor(input => input.UsageLimit).InclusiveBetween(1, DiscountLimits.UsageLimitMax).WithMessage(EventMessages.DiscountUsageLimitInvalid).When(input => input.UsageLimit is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for PricePreviewQueryDTO: the event and the ticket are positive identifiers and the quantity is 1 to 100. Whether the ticket is a
    /// live ticket of an event of the parish and the quantity is within its tickets per order are business rules of the procedure.
    /// </summary>
    public class PricePreviewQueryDTOValidator: AbstractValidator<PricePreviewQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the preview query.
        /// </summary>
        public PricePreviewQueryDTOValidator()
        {
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(EventMessages.EventIdRequired);
            RuleFor(input => input.TicketId).GreaterThan(0).WithMessage(EventMessages.DiscountTicketRequired);
            RuleFor(input => input.Quantity).InclusiveBetween(TicketLimits.PerOrderMin, TicketLimits.PerOrderMax).WithMessage(EventMessages.PreviewQuantityInvalid);
        }
    }
}
