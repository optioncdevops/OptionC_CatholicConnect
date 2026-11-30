namespace CatholicConnect.Parish.API.Tests.Validators.StoreSalesReport
{
    /// <summary>
    /// Tests for the sales report validators of the Virtual Store: the daily sales query (paging, the sort whitelist date, total and sales, the day range and a period of at most 366
    /// days) and the item sales query (paging, the sort whitelist name, code, sold and amount, the category and the day range). Every message is the catalog text.
    /// </summary>
    public class StoreSalesReportValidatorTests
    {
        /// <summary>The messages of the errors of a validation.</summary>
        /// <param name="result">The result.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(FluentValidation.Results.ValidationResult result)
        {
            return [.. result.Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The daily query passes with no values, with a known sort and with a period of 366 days, and refuses the rest.</summary>
        [Fact]
        public void DailyQuery_IsChecked()
        {
            var validator = new StoreDailySalesQueryDTOValidator();
            var start = new DateTime(2026, 1, 1);

            Assert.True(validator.Validate(new StoreDailySalesQueryDTO()).IsValid);
            Assert.True(validator.Validate(new StoreDailySalesQueryDTO { SortBy = StoreLimits.SortBySales, DateFrom = start, DateTo = start.AddDays(StoreLimits.ReportDaysMax - 1) }).IsValid);
            Assert.Equal([ParishMessages.StoreReportPeriodTooLong], Messages(validator.Validate(new StoreDailySalesQueryDTO { DateFrom = start, DateTo = start.AddDays(StoreLimits.ReportDaysMax) })));
            Assert.Equal([ParishMessages.StoreDateRangeInvalid], Messages(validator.Validate(new StoreDailySalesQueryDTO { DateFrom = start.AddDays(1), DateTo = start })));
            Assert.Equal([ValidationMessages.SortByInvalid], Messages(validator.Validate(new StoreDailySalesQueryDTO { SortBy = "secret" })));
            Assert.False(validator.Validate(new StoreDailySalesQueryDTO { PageNumber = 0 }).IsValid);
        }

        /// <summary>The item query passes with a known sort, a category and a period, and refuses the rest.</summary>
        [Fact]
        public void ItemQuery_IsChecked()
        {
            var validator = new StoreItemSalesQueryDTOValidator();

            Assert.True(validator.Validate(new StoreItemSalesQueryDTO()).IsValid);
            Assert.True(validator.Validate(new StoreItemSalesQueryDTO { SortBy = StoreLimits.SortByAmount, CategoryId = 3, DateFrom = new DateTime(2026, 11, 1), DateTo = new DateTime(2026, 11, 30) }).IsValid);
            Assert.Equal([ValidationMessages.SortByInvalid], Messages(validator.Validate(new StoreItemSalesQueryDTO { SortBy = "secret" })));
            Assert.Equal([ParishMessages.StoreCategoryInvalid], Messages(validator.Validate(new StoreItemSalesQueryDTO { CategoryId = 0 })));
            Assert.Equal([ParishMessages.StoreDateRangeInvalid], Messages(validator.Validate(new StoreItemSalesQueryDTO { DateFrom = new DateTime(2026, 11, 2), DateTo = new DateTime(2026, 11, 1) })));
        }
    }
}
