namespace CatholicConnect.Parish.API.Validators.StoreOrder
{
    /// <summary>
    /// FluentValidation validator for StoreOrderIdDTO: the order identifier is above 0. Used by the reads of one order and by the validators of the order writes.
    /// </summary>
    public class StoreOrderIdDTOValidator: AbstractValidator<StoreOrderIdDTO>
    {
        /// <summary>
        /// Declares the rule of the order identifier.
        /// </summary>
        public StoreOrderIdDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.OrderId).GreaterThan(0).WithMessage(ParishMessages.StoreOrderInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreOrderQueryDTO: the shared paging, search and sort rules, the sort whitelist (date, number, total, expires), the filters (a status 1 to 11, a
    /// member, 1 to 720 expiring hours) and a day range whose start is not after its end.
    /// </summary>
    public class StoreOrderQueryDTOValidator: AbstractValidator<StoreOrderQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the order queue query.
        /// </summary>
        public StoreOrderQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is StoreLimits.SortByDate or StoreLimits.SortByNumber or StoreLimits.SortByTotal or StoreLimits.SortByExpires)
                .WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.OrderStatus).InclusiveBetween(StoreLimits.OrderStatusNew, StoreLimits.OrderStatusAwaitingPayment).WithMessage(ParishMessages.StoreOrderStatusInvalid).When(input => input.OrderStatus is not null);
            RuleFor(input => input.MemberId).GreaterThan(0).WithMessage(ParishMessages.StoreMemberInvalid).When(input => input.MemberId is not null);
            RuleFor(input => input.ExpiringHours).InclusiveBetween(1, StoreLimits.ExpiringHoursMax).WithMessage(ParishMessages.StoreExpiringHoursInvalid).When(input => input.ExpiringHours is not null);
            RuleFor(input => input.DateTo).GreaterThanOrEqualTo(input => input.DateFrom).WithMessage(ParishMessages.StoreDateRangeInvalid).When(input => input.DateFrom is not null && input.DateTo is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreOrderStatusDTO: a positive order, a new status of Confirmed, Packed or Ready For Pickup and a note within its column.
    /// </summary>
    public class StoreOrderStatusDTOValidator: AbstractValidator<StoreOrderStatusDTO>
    {
        /// <summary>
        /// Declares the rules of a status change.
        /// </summary>
        public StoreOrderStatusDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new StoreOrderIdDTOValidator());
            RuleFor(input => input.ToStatus).InclusiveBetween(StoreLimits.OrderStatusConfirmed, StoreLimits.OrderStatusReady).WithMessage(ParishMessages.StoreOrderToStatusInvalid);
            RuleFor(input => input.Note).MaximumLength(StoreLimits.OrderReasonMaxLength).WithMessage(ParishMessages.StoreOrderNoteTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreOrderCompleteDTO: the shared rules of a submission (notes and key), a positive order and at most one payment for each method with a method
    /// of 1 to 4, an amount above 0 and a reference within its column. The payments may be empty: whether they cover the total is decided in the procedure.
    /// </summary>
    public class StoreOrderCompleteDTOValidator: AbstractValidator<StoreOrderCompleteDTO>
    {
        /// <summary>
        /// Declares the rules of the completion of an order.
        /// </summary>
        public StoreOrderCompleteDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new StoreSaleBaseDTOValidator());
            RuleFor(input => input.OrderId).GreaterThan(0).WithMessage(ParishMessages.StoreOrderInvalid);
            RuleFor(input => input.Notes).MaximumLength(StoreLimits.OrderReasonMaxLength).WithMessage(ParishMessages.StoreOrderCompleteNotesTooLong).When(input => input is not StoreDeliveryDeliveredDTO);
            RuleFor(input => input.Payments).Must(payments => payments.Count <= StoreLimits.SalePaymentsMax && payments.Select(payment => payment.Method).Distinct().Count() == payments.Count).WithMessage(ParishMessages.StorePaymentsInvalid);
            RuleForEach(input => input.Payments).ChildRules(payment =>
            {
                payment.RuleFor(item => item.Method).InclusiveBetween(StoreLimits.PaymentMethodCash, StoreLimits.PaymentMethodOther).WithMessage(ParishMessages.StoreMethodInvalid);
                payment.RuleFor(item => item.Amount).Must(amount => amount is > 0m and <= StoreLimits.SaleAmountMax).WithMessage(ParishMessages.StorePaymentAmountInvalid);
                payment.RuleFor(item => item.Reference).MaximumLength(StoreLimits.PaymentReferenceMaxLength).WithMessage(ParishMessages.StorePaymentReferenceTooLong);
            });
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreOrderCancelDTO: a positive order and a reason that is required and within its column.
    /// </summary>
    public class StoreOrderCancelDTOValidator: AbstractValidator<StoreOrderCancelDTO>
    {
        /// <summary>
        /// Declares the rules of the cancellation of an order.
        /// </summary>
        public StoreOrderCancelDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new StoreOrderIdDTOValidator());
            RuleFor(input => input.Reason).NotEmpty().WithMessage(ParishMessages.StoreOrderReasonRequired)
                .MaximumLength(StoreLimits.OrderReasonMaxLength).WithMessage(ParishMessages.StoreOrderReasonTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreOrderExtendDTO: a positive order and 1 to 720 hours.
    /// </summary>
    public class StoreOrderExtendDTOValidator: AbstractValidator<StoreOrderExtendDTO>
    {
        /// <summary>
        /// Declares the rules of the extension of a hold.
        /// </summary>
        public StoreOrderExtendDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new StoreOrderIdDTOValidator());
            RuleFor(input => input.Hours).InclusiveBetween(1, StoreLimits.ReservationHoursMax).WithMessage(ParishMessages.StoreOrderHoursInvalid);
        }
    }
}
