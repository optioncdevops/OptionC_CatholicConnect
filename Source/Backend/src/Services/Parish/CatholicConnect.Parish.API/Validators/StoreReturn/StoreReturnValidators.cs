namespace CatholicConnect.Parish.API.Validators.StoreReturn
{
    /// <summary>
    /// FluentValidation validator for StoreReturnDTO: the shared rules of a sale and a return (notes, required submission key), a positive sale, a required reason within its
    /// column, a refund method of 1 to 4 and one to 100 different sale lines with a quantity of 1 to 99,999.
    /// </summary>
    public class StoreReturnDTOValidator: AbstractValidator<StoreReturnDTO>
    {
        /// <summary>
        /// Declares the rules of the New Return form.
        /// </summary>
        public StoreReturnDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new StoreSaleBaseDTOValidator());
            RuleFor(input => input.SaleId).GreaterThan(0).WithMessage(ParishMessages.StoreSaleInvalid);
            RuleFor(input => input.Reason).NotEmpty().WithMessage(ParishMessages.StoreReasonRequired).MaximumLength(StoreLimits.ReturnReasonMaxLength).WithMessage(ParishMessages.StoreReturnReasonTooLong);
            RuleFor(input => input.RefundMethod).InclusiveBetween(StoreLimits.PaymentMethodCash, StoreLimits.PaymentMethodOther).WithMessage(ParishMessages.StoreMethodInvalid);
            RuleFor(input => input.Lines).NotEmpty().WithMessage(ParishMessages.StoreReturnLinesInvalid)
                .Must(lines => lines.Count <= StoreLimits.SaleLinesMax && lines.Select(line => line.SaleLineId).Distinct().Count() == lines.Count).WithMessage(ParishMessages.StoreReturnLinesInvalid);
            RuleForEach(input => input.Lines).ChildRules(line =>
            {
                line.RuleFor(item => item.SaleLineId).GreaterThan(0).WithMessage(ParishMessages.StoreReturnLinesInvalid);
                line.RuleFor(item => item.Quantity).InclusiveBetween(1, StoreLimits.QuantityMax).WithMessage(ParishMessages.StoreReturnLinesInvalid);
            });
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreReturnQueryDTO: the shared paging, search and sort rules, the sort whitelist (date, number, amount), a positive sale and a day range
    /// whose start is not after its end.
    /// </summary>
    public class StoreReturnQueryDTOValidator: AbstractValidator<StoreReturnQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the returns list query.
        /// </summary>
        public StoreReturnQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is StoreLimits.SortByDate or StoreLimits.SortByNumber or StoreLimits.SortByAmount)
                .WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.SaleId).GreaterThan(0).WithMessage(ParishMessages.StoreSaleInvalid).When(input => input.SaleId is not null);
            RuleFor(input => input.DateTo).GreaterThanOrEqualTo(input => input.DateFrom).WithMessage(ParishMessages.StoreDateRangeInvalid).When(input => input.DateFrom is not null && input.DateTo is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreReturnIdDTO: a positive return identifier.
    /// </summary>
    public class StoreReturnIdDTOValidator: AbstractValidator<StoreReturnIdDTO>
    {
        /// <summary>
        /// Declares the rules of the return lookup.
        /// </summary>
        public StoreReturnIdDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.ReturnId).GreaterThan(0).WithMessage(ParishMessages.StoreReturnInvalid);
        }
    }
}
