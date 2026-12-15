namespace CatholicConnect.Parish.API.Validators.StoreShop
{
    /// <summary>
    /// FluentValidation validator for StoreCartLineDTO: a positive item and a quantity of 0 to 99,999 (0 removes the line).
    /// </summary>
    public class StoreCartLineDTOValidator: AbstractValidator<StoreCartLineDTO>
    {
        /// <summary>
        /// Declares the rules of a cart line.
        /// </summary>
        public StoreCartLineDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.ItemId).GreaterThan(0).WithMessage(ParishMessages.StoreItemInvalid);
            RuleFor(input => input.Quantity).InclusiveBetween(0, StoreLimits.QuantityMax).WithMessage(ParishMessages.StoreCartQuantityInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreOrderPlaceDTO: the shared rules of a submission, the note within its column and the submission key, which is required; the fulfilment type
    /// is Pickup or Delivery and, for a delivery, the address is required and valid (a pickup ignores the address).
    /// </summary>
    public class StoreOrderPlaceDTOValidator: AbstractValidator<StoreOrderPlaceDTO>
    {
        /// <summary>
        /// Declares the rules of the placing of an order.
        /// </summary>
        public StoreOrderPlaceDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new StoreSaleBaseDTOValidator());
            RuleFor(input => input.FulfilmentType).InclusiveBetween(StoreLimits.FulfilmentPickup, StoreLimits.FulfilmentDelivery).WithMessage(ParishMessages.StoreFulfilmentInvalid);
            RuleFor(input => input.PaymentMode).Equal(StorePaymentLimits.PaymentModeOnline).WithMessage(StorePaymentMessages.PaymentModeInvalid);
            RuleFor(input => input.Address).NotNull().WithMessage(ParishMessages.StoreDeliveryAddressRequired).When(input => input.FulfilmentType == StoreLimits.FulfilmentDelivery);
            RuleFor(input => input.Address!).SetValidator(new StoreDeliveryAddressDTOValidator()).When(input => input.FulfilmentType == StoreLimits.FulfilmentDelivery && input.Address is not null);
            RuleFor(input => input.Gift!).SetValidator(new StoreOrderGiftDTOValidator()).When(input => input.Gift is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreOrderGiftDTO: the name and the e-mail address of the person the gift is for are required, and the message is optional, all within their columns.
    /// </summary>
    public class StoreOrderGiftDTOValidator: AbstractValidator<StoreOrderGiftDTO>
    {
        /// <summary>
        /// Defines the rules of the gift details.
        /// </summary>
        public StoreOrderGiftDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.RecipientName).NotEmpty().WithMessage(ParishMessages.StoreGiftRecipientNameRequired).MaximumLength(StoreLimits.GiftRecipientNameMaxLength).WithMessage(ParishMessages.StoreGiftRecipientNameTooLong);
            RuleFor(input => input.RecipientEmail).NotEmpty().WithMessage(ParishMessages.StoreGiftRecipientEmailRequired).MaximumLength(StoreLimits.GiftRecipientEmailMaxLength).WithMessage(ParishMessages.StoreGiftRecipientEmailTooLong).EmailAddress().WithMessage(ParishMessages.EmailInvalid);
            RuleFor(input => input.RecipientPhone).Must(phone => !string.IsNullOrWhiteSpace(phone) && phone.Trim().Length is >= StoreLimits.PhoneMinLength and <= StoreLimits.PhoneMaxLength
                && phone.All(letter => char.IsAsciiDigit(letter) || StoreLimits.PhoneExtraCharacters.Contains(letter)))
                .WithMessage(ParishMessages.StoreGiftRecipientPhoneInvalid);
            RuleFor(input => input.Message).MaximumLength(StoreLimits.GiftMessageMaxLength).WithMessage(ParishMessages.StoreGiftMessageTooLong).When(input => input.Message is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreMyOrderCancelDTO: a positive order and an optional reason within its column.
    /// </summary>
    public class StoreMyOrderCancelDTOValidator: AbstractValidator<StoreMyOrderCancelDTO>
    {
        /// <summary>
        /// Declares the rules of the cancellation of an own order.
        /// </summary>
        public StoreMyOrderCancelDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new StoreOrderIdDTOValidator());
            RuleFor(input => input.Reason).MaximumLength(StoreLimits.OrderReasonMaxLength).WithMessage(ParishMessages.StoreOrderReasonTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreMyOrderQueryDTO: the shared paging, search and sort rules, the sort whitelist (date, number, total) and the status filter (1 to 11).
    /// </summary>
    public class StoreMyOrderQueryDTOValidator: AbstractValidator<StoreMyOrderQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the My Orders query.
        /// </summary>
        public StoreMyOrderQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is StoreLimits.SortByDate or StoreLimits.SortByNumber or StoreLimits.SortByTotal)
                .WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.OrderStatus).InclusiveBetween(StoreLimits.OrderStatusNew, StoreLimits.OrderStatusAwaitingPayment).WithMessage(ParishMessages.StoreOrderStatusInvalid).When(input => input.OrderStatus is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreMyReceiptQueryDTO: the shared paging, search and sort rules and the sort whitelist (date, receipt, total).
    /// </summary>
    public class StoreMyReceiptQueryDTOValidator: AbstractValidator<StoreMyReceiptQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the My Receipts query.
        /// </summary>
        public StoreMyReceiptQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is StoreLimits.SortByDate or StoreLimits.SortByReceipt or StoreLimits.SortByTotal)
                .WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreMyReturnQueryDTO: the shared paging, search and sort rules and the sort whitelist (date, number, amount).
    /// </summary>
    public class StoreMyReturnQueryDTOValidator: AbstractValidator<StoreMyReturnQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the My Returns query.
        /// </summary>
        public StoreMyReturnQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is StoreLimits.SortByDate or StoreLimits.SortByNumber or StoreLimits.SortByAmount)
                .WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }
}
