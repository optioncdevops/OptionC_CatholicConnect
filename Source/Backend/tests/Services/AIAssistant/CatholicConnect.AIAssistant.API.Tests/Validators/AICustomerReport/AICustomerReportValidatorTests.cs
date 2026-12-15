namespace CatholicConnect.AIAssistant.API.Tests.Validators.AICustomerReport
{
    /// <summary>
    /// Tests for the AI Customer Report validator: the date range is required, at most 400 days with the last day included, the kind and the usage filter are 1 or 2, the sort column is on the whitelist.
    /// </summary>
    public class AICustomerReportValidatorTests
    {
        private static readonly DateTime _day = new(2026, 3, 1);

        private static List<string> Messages(FluentValidation.Results.ValidationResult result)
        {
            return [.. result.Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>
        /// A range with every filter inside its allowed values and each sort column of the whitelist is valid.
        /// </summary>
        /// <param name="sort">The sort column.</param>
        [Theory]
        [InlineData("CustomerName")]
        [InlineData("IsEnabled")]
        [InlineData("Requests")]
        [InlineData("WeightedTokens")]
        [InlineData("LastUsedAt")]
        [InlineData("weightedtokens")]
        public void Query_AllowedValues_AreValid(string sort)
        {
            var query = new AICustomerReportQueryDTO { DateFrom = _day, DateTo = _day.AddDays(30), TenantType = 1, IsEnabled = false, Usage = 2, Search = "St", SortBy = sort };

            Assert.True(new AICustomerReportQueryDTOValidator().Validate(query).IsValid);
        }

        /// <summary>
        /// Both ends of the range are required.
        /// </summary>
        [Fact]
        public void Query_MissingRange_IsRefused()
        {
            var validator = new AICustomerReportQueryDTOValidator();

            Assert.Contains(AIUsageMessages.DateRangeRequired, Messages(validator.Validate(new AICustomerReportQueryDTO())));
            Assert.Contains(AIUsageMessages.DateRangeRequired, Messages(validator.Validate(new AICustomerReportQueryDTO { DateFrom = _day })));
            Assert.Contains(AIUsageMessages.DateRangeRequired, Messages(validator.Validate(new AICustomerReportQueryDTO { DateTo = _day })));
        }

        /// <summary>
        /// A reversed range is refused, the same day is valid, 400 days with the last day included is valid and 401 days is refused.
        /// </summary>
        [Fact]
        public void Query_RangeLimits_AreChecked()
        {
            var validator = new AICustomerReportQueryDTOValidator();

            Assert.Contains(AIUsageMessages.DateRangeInvalid, Messages(validator.Validate(new AICustomerReportQueryDTO { DateFrom = _day.AddDays(1), DateTo = _day })));
            Assert.True(validator.Validate(new AICustomerReportQueryDTO { DateFrom = _day.AddHours(15), DateTo = _day }).IsValid);
            Assert.True(validator.Validate(new AICustomerReportQueryDTO { DateFrom = _day, DateTo = _day.AddDays(AIUsageLimits.MaxRangeDays - 1) }).IsValid);
            Assert.Contains(AIUsageMessages.DateRangeTooLong, Messages(validator.Validate(new AICustomerReportQueryDTO { DateFrom = _day, DateTo = _day.AddDays(AIUsageLimits.MaxRangeDays) })));
        }

        /// <summary>
        /// A kind, a usage filter or a sort column outside the allowed values is refused with its message, and so is a page size over the maximum.
        /// </summary>
        [Fact]
        public void Query_BadFilters_AreRefused()
        {
            var validator = new AICustomerReportQueryDTOValidator();
            var range = new AICustomerReportQueryDTO { DateFrom = _day, DateTo = _day.AddDays(5) };

            Assert.Contains(AICustomerMessages.TenantTypeInvalid, Messages(validator.Validate(new AICustomerReportQueryDTO { DateFrom = range.DateFrom, DateTo = range.DateTo, TenantType = 3 })));
            Assert.Contains(AICustomerReportMessages.UsageInvalid, Messages(validator.Validate(new AICustomerReportQueryDTO { DateFrom = range.DateFrom, DateTo = range.DateTo, Usage = 0 })));
            Assert.Contains(AICustomerReportMessages.UsageInvalid, Messages(validator.Validate(new AICustomerReportQueryDTO { DateFrom = range.DateFrom, DateTo = range.DateTo, Usage = 3 })));
            Assert.Contains(ValidationMessages.SortByInvalid, Messages(validator.Validate(new AICustomerReportQueryDTO { DateFrom = range.DateFrom, DateTo = range.DateTo, SortBy = "CustomerName; DROP TABLE x" })));
            Assert.False(validator.Validate(new AICustomerReportQueryDTO { DateFrom = range.DateFrom, DateTo = range.DateTo, PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }
    }
}
