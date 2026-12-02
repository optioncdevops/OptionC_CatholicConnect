namespace CatholicConnect.Event.API.Validators.InKindItem
{
    /// <summary>
    /// FluentValidation validator for InKindItemDTO (add and update, decision P8-6): the item name (1 to 50 characters) and the required quantity (a whole number from 1
    /// to 99,999). The unique name and the 200-item limit are business rules of the procedure.
    /// </summary>
    public class InKindItemDTOValidator: AbstractValidator<InKindItemDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public InKindItemDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(EventMessages.InKindItemNameRequired).Must(name => name.Trim().Length <= InKindLimits.ItemNameMaxLength).WithMessage(EventMessages.InKindItemNameRequired);
            RuleFor(input => input.RequiredQuantity).InclusiveBetween(InKindLimits.RequiredQuantityMin, InKindLimits.RequiredQuantityMax).WithMessage(EventMessages.InKindRequiredQuantityInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for InKindGiftDTO (add and update, decision P8-8): the donor name (1 to 100 characters), the role (at most 50), the quantity (a whole number
    /// from 1 to 99,999) and the gift date (a yyyy-MM-dd date; whether it is after today in the event's time zone is a business rule of the procedure).
    /// </summary>
    public class InKindGiftDTOValidator: AbstractValidator<InKindGiftDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public InKindGiftDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.DonorName).NotEmpty().WithMessage(EventMessages.InKindGiftDonorRequired).Must(name => name.Trim().Length <= InKindLimits.DonorNameMaxLength).WithMessage(EventMessages.InKindGiftDonorRequired);
            RuleFor(input => input.DonorRole).Must(role => role is null || role.Trim().Length <= InKindLimits.DonorRoleMaxLength).WithMessage(EventMessages.InKindGiftRoleTooLong);
            RuleFor(input => input.Quantity).InclusiveBetween(InKindLimits.GiftQuantityMin, InKindLimits.GiftQuantityMax).WithMessage(EventMessages.InKindGiftQuantityInvalid);
            RuleFor(input => input.GiftDate).Must(date => ConversionHelper.ToDateOnlyNull(date, EventLimits.DateFormat) is not null).WithMessage(EventMessages.InKindGiftDateInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for InKindGiftQueryDTO (the donor gifts of an item): the event, paging, search and sort rules of EventContentQueryDTOValidator and the
    /// item, a positive identifier.
    /// </summary>
    public class InKindGiftQueryDTOValidator: AbstractValidator<InKindGiftQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public InKindGiftQueryDTOValidator()
        {
            Include(new EventContentQueryDTOValidator());
            RuleFor(input => input.ItemId).GreaterThan(0).WithMessage(EventMessages.InKindItemIdRequired);
        }
    }
}
