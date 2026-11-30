namespace CatholicConnect.Parish.API.Validators.StoreSalesReport
{
    /// <summary>
    /// FluentValidation validator for StoreDailySalesQueryDTO: the shared paging and sort rules, the sort whitelist (date, total, sales) and a period whose start is not after its end and
    /// that covers at most 366 days.
    /// </summary>
    public class StoreDailySalesQueryDTOValidator: AbstractValidator<StoreDailySalesQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the daily sales report query.
        /// </summary>
        public StoreDailySalesQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is StoreLimits.SortByDate or StoreLimits.SortByTotal or StoreLimits.SortBySales).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.DateTo).GreaterThanOrEqualTo(input => input.DateFrom).WithMessage(ParishMessages.StoreDateRangeInvalid).When(input => input.DateFrom is not null && input.DateTo is not null);
            RuleFor(input => input).Must(input => (input.DateTo!.Value - input.DateFrom!.Value).TotalDays < StoreLimits.ReportDaysMax).WithMessage(ParishMessages.StoreReportPeriodTooLong)
                .When(input => input.DateFrom is not null && input.DateTo is not null && input.DateTo >= input.DateFrom);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreItemSalesQueryDTO: the shared paging, search and sort rules, the sort whitelist (name, code, sold, net amount), a positive category and
    /// a period whose start is not after its end.
    /// </summary>
    public class StoreItemSalesQueryDTOValidator: AbstractValidator<StoreItemSalesQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the item sales report query.
        /// </summary>
        public StoreItemSalesQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is StoreLimits.SortByName or StoreLimits.SortByCode or StoreLimits.SortBySold or StoreLimits.SortByAmount)
                .WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(ParishMessages.StoreCategoryInvalid).When(input => input.CategoryId is not null);
            RuleFor(input => input.DateTo).GreaterThanOrEqualTo(input => input.DateFrom).WithMessage(ParishMessages.StoreDateRangeInvalid).When(input => input.DateFrom is not null && input.DateTo is not null);
        }
    }
}
