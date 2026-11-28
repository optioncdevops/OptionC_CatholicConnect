namespace CatholicConnect.Parish.API.Validators.StoreSale
{
    /// <summary>
    /// FluentValidation validator for StoreSaleBaseDTO: the notes within their column and the submission key, which is required (letters, digits, hyphens and underscores, at most
    /// 64 characters). Included by the validators of a sale and a return.
    /// </summary>
    public class StoreSaleBaseDTOValidator: AbstractValidator<StoreSaleBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of a sale and a return.
        /// </summary>
        public StoreSaleBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Notes).MaximumLength(StoreLimits.SaleNotesMaxLength).WithMessage(ParishMessages.StoreSaleNotesTooLong);
            RuleFor(input => input.IdempotencyKey).Must(key => key is not null && key.Length > 0 && key.Length <= StoreLimits.IdempotencyKeyMaxLength && key.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_')).WithMessage(ParishMessages.StoreIdempotencyKeyInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreSaleDTO: the shared rules, a positive member, a customer name within its column, a discount (a type of 1 or 2 with a value from 0 to
    /// the amount limit, at most 100 for a percent, both or neither), one to 100 different items with a quantity of 1 to 99,999 and at most one payment for each method with a
    /// method of 1 to 4, an amount above 0 and a reference within its column.
    /// </summary>
    public class StoreSaleDTOValidator: AbstractValidator<StoreSaleDTO>
    {
        /// <summary>
        /// Declares the rules of the New Sale form.
        /// </summary>
        public StoreSaleDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new StoreSaleBaseDTOValidator());
            RuleFor(input => input.MemberId).GreaterThan(0).WithMessage(ParishMessages.StoreMemberInvalid).When(input => input.MemberId is not null);
            RuleFor(input => input.CustomerName).MaximumLength(StoreLimits.CustomerNameMaxLength).WithMessage(ParishMessages.StoreCustomerNameTooLong);
            RuleFor(input => input.DiscountType).InclusiveBetween(StoreLimits.DiscountPercent, StoreLimits.DiscountAmount).WithMessage(ParishMessages.StoreDiscountTypeInvalid).When(input => input.DiscountType is not null);
            RuleFor(input => input).Must(input => (input.DiscountType is null) == (input.DiscountValue is null)).WithMessage(ParishMessages.StoreDiscountTypeInvalid);
            RuleFor(input => input.DiscountValue).InclusiveBetween(0m, StoreLimits.SaleAmountMax).WithMessage(ParishMessages.StoreDiscountValueInvalid).When(input => input.DiscountValue is not null);
            RuleFor(input => input.DiscountValue).LessThanOrEqualTo(StoreLimits.PercentMax).WithMessage(ParishMessages.StoreDiscountValueInvalid).When(input => input.DiscountType == StoreLimits.DiscountPercent && input.DiscountValue is not null);
            RuleFor(input => input.Lines).NotEmpty().WithMessage(ParishMessages.StoreSaleLinesInvalid)
                .Must(lines => lines.Count <= StoreLimits.SaleLinesMax && lines.Select(line => line.ItemId).Distinct().Count() == lines.Count).WithMessage(ParishMessages.StoreSaleLinesInvalid);
            RuleForEach(input => input.Lines).ChildRules(line =>
            {
                line.RuleFor(item => item.ItemId).GreaterThan(0).WithMessage(ParishMessages.StoreItemInvalid);
                line.RuleFor(item => item.Quantity).InclusiveBetween(1, StoreLimits.QuantityMax).WithMessage(ParishMessages.StoreStockQuantityInvalid);
            });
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
    /// FluentValidation validator for StoreSaleQueryDTO: the shared paging, search and sort rules, the sort whitelist (date, receipt, total, customer), the filters (a payment
    /// method 1 to 4, a sale status 1 to 3, a member) and a day range whose start is not after its end.
    /// </summary>
    public class StoreSaleQueryDTOValidator: AbstractValidator<StoreSaleQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the sales history query.
        /// </summary>
        public StoreSaleQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is StoreLimits.SortByDate or StoreLimits.SortByReceipt or StoreLimits.SortByTotal or StoreLimits.SortByCustomer)
                .WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.PaymentMethod).InclusiveBetween(StoreLimits.PaymentMethodCash, StoreLimits.PaymentMethodOther).WithMessage(ParishMessages.StorePaymentMethodInvalid).When(input => input.PaymentMethod is not null);
            RuleFor(input => input.SaleStatus).InclusiveBetween(StoreLimits.SaleStatusCompleted, StoreLimits.SaleStatusFullyReturned).WithMessage(ParishMessages.StoreSaleStatusInvalid).When(input => input.SaleStatus is not null);
            RuleFor(input => input.MemberId).GreaterThan(0).WithMessage(ParishMessages.StoreMemberInvalid).When(input => input.MemberId is not null);
            RuleFor(input => input.DateTo).GreaterThanOrEqualTo(input => input.DateFrom).WithMessage(ParishMessages.StoreDateRangeInvalid).When(input => input.DateFrom is not null && input.DateTo is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreSalesPeriodQueryDTO: a period whose start is not after its end.
    /// </summary>
    public class StoreSalesPeriodQueryDTOValidator: AbstractValidator<StoreSalesPeriodQueryDTO>
    {
        /// <summary>
        /// Declares the rules of a period.
        /// </summary>
        public StoreSalesPeriodQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.DateTo).GreaterThanOrEqualTo(input => input.DateFrom).WithMessage(ParishMessages.StoreDateRangeInvalid).When(input => input.DateFrom is not null && input.DateTo is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreSaleItemQueryDTO: a search within the shared length and a positive category.
    /// </summary>
    public class StoreSaleItemQueryDTOValidator: AbstractValidator<StoreSaleItemQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the item search of the New Sale form.
        /// </summary>
        public StoreSaleItemQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Search).MaximumLength(Constant.Paging.MaxSearchLength).WithMessage(ValidationMessages.SearchTooLong);
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(ParishMessages.StoreCategoryInvalid).When(input => input.CategoryId is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreSaleMemberQueryDTO: a search within the shared length.
    /// </summary>
    public class StoreSaleMemberQueryDTOValidator: AbstractValidator<StoreSaleMemberQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the member search of the New Sale form.
        /// </summary>
        public StoreSaleMemberQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Search).MaximumLength(Constant.Paging.MaxSearchLength).WithMessage(ValidationMessages.SearchTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreSaleLookupDTO: a positive sale identifier or a receipt number of at most 30 characters (one of the two is required).
    /// </summary>
    public class StoreSaleLookupDTOValidator: AbstractValidator<StoreSaleLookupDTO>
    {
        /// <summary>
        /// Declares the rules of the sale lookup.
        /// </summary>
        public StoreSaleLookupDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.SaleId).GreaterThan(0).WithMessage(ParishMessages.StoreSaleInvalid).When(input => input.SaleId is not null);
            RuleFor(input => input.ReceiptNumber).MaximumLength(StoreLimits.ReceiptNumberMaxLength).WithMessage(ParishMessages.StoreSaleInvalid);
            RuleFor(input => input).Must(input => input.SaleId is not null || !string.IsNullOrWhiteSpace(input.ReceiptNumber)).WithMessage(ParishMessages.StoreSaleInvalid);
        }
    }
}
