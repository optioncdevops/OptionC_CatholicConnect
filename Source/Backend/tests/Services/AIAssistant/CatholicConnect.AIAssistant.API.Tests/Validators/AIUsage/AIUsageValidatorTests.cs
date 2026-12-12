namespace CatholicConnect.AIAssistant.API.Tests.Validators.AIUsage
{
    /// <summary>
    /// Tests for the usage validators: the date range (first day not after the last, at most 400 days), the filters, the status, the sort whitelist, and the summary's required dates.
    /// </summary>
    public class AIUsageValidatorTests
    {
        private static readonly DateTime _first = new(2026, 1, 1);

        /// <summary>
        /// A list with no filter, and a list with every filter in range, are valid.
        /// </summary>
        [Fact]
        public void List_NoFilterAndFullFilter_AreValid()
        {
            var full = new AIUsageQueryDTO { AccountId = 5, ModelId = 2, Status = AIUsageOutcome.Blocked, DateFrom = _first, DateTo = _first.AddDays(30), SortBy = "WeightedTokens", SortDescending = true };

            Assert.True(new AIUsageQueryDTOValidator().Validate(new AIUsageQueryDTO()).IsValid);
            Assert.True(new AIUsageQueryDTOValidator().Validate(full).IsValid);
        }

        /// <summary>
        /// The first day after the last day is refused.
        /// </summary>
        [Fact]
        public void List_FirstDayAfterLastDay_IsRefused()
        {
            var result = new AIUsageQueryDTOValidator().Validate(new AIUsageQueryDTO { DateFrom = _first.AddDays(2), DateTo = _first });

            Assert.Contains(result.Errors, error => error.ErrorMessage == AIUsageMessages.DateRangeInvalid);
        }

        /// <summary>
        /// A range of exactly 400 days (both days counted) is valid and 401 is refused; a time of day does not move the boundary.
        /// </summary>
        [Fact]
        public void List_RangeBoundary_Is400Days()
        {
            var atLimit = new AIUsageQueryDTO { DateFrom = _first, DateTo = _first.AddDays(AIUsageLimits.MaxRangeDays - 1).AddHours(23) };
            var over = new AIUsageQueryDTO { DateFrom = _first, DateTo = _first.AddDays(AIUsageLimits.MaxRangeDays) };

            Assert.True(new AIUsageQueryDTOValidator().Validate(atLimit).IsValid);
            Assert.Contains(new AIUsageQueryDTOValidator().Validate(over).Errors, error => error.ErrorMessage == AIUsageMessages.DateRangeTooLong);
        }

        /// <summary>
        /// A non-positive account or model filter and a status outside 1 to 3 are refused.
        /// </summary>
        [Fact]
        public void List_BadFilters_AreRefused()
        {
            Assert.Contains(new AIUsageQueryDTOValidator().Validate(new AIUsageQueryDTO { AccountId = 0 }).Errors, error => error.ErrorMessage == AIUsageMessages.FilterIdInvalid);
            Assert.Contains(new AIUsageQueryDTOValidator().Validate(new AIUsageQueryDTO { ModelId = -1 }).Errors, error => error.ErrorMessage == AIUsageMessages.FilterIdInvalid);
            Assert.Contains(new AIUsageQueryDTOValidator().Validate(new AIUsageQueryDTO { Status = 4 }).Errors, error => error.ErrorMessage == AIUsageMessages.StatusInvalid);
            Assert.Contains(new AIUsageQueryDTOValidator().Validate(new AIUsageQueryDTO { Status = 0 }).Errors, error => error.ErrorMessage == AIUsageMessages.StatusInvalid);
        }

        /// <summary>
        /// The list accepts only its two sort columns; a column of the summary, an unknown column and an injection attempt are refused.
        /// </summary>
        /// <param name="column">The sort column.</param>
        /// <param name="valid">Whether it is accepted.</param>
        [Theory]
        [InlineData("CreatedAt", true)]
        [InlineData("weightedtokens", true)]
        [InlineData("Cost", false)]
        [InlineData("AccountName", false)]
        [InlineData("Id; DROP TABLE x", false)]
        [InlineData("1", false)]
        public void List_SortColumn_IsWhitelisted(string column, bool valid)
        {
            var result = new AIUsageQueryDTOValidator().Validate(new AIUsageQueryDTO { SortBy = column });

            Assert.Equal(valid, result.IsValid);
        }

        /// <summary>
        /// The summary needs both days, and then the same range rules apply.
        /// </summary>
        [Fact]
        public void Summary_BothDaysAreRequiredAndRangeChecked()
        {
            var valid = new AIUsageSummaryQueryDTO { DateFrom = _first, DateTo = _first.AddDays(30), SortBy = "Requests" };

            Assert.True(new AIUsageSummaryQueryDTOValidator().Validate(valid).IsValid);
            Assert.Contains(new AIUsageSummaryQueryDTOValidator().Validate(new AIUsageSummaryQueryDTO { DateTo = _first }).Errors, error => error.ErrorMessage == AIUsageMessages.DateRangeRequired);
            Assert.Contains(new AIUsageSummaryQueryDTOValidator().Validate(new AIUsageSummaryQueryDTO { DateFrom = _first }).Errors, error => error.ErrorMessage == AIUsageMessages.DateRangeRequired);
            Assert.Contains(new AIUsageSummaryQueryDTOValidator().Validate(new AIUsageSummaryQueryDTO { DateFrom = _first, DateTo = _first.AddDays(500) }).Errors, error => error.ErrorMessage == AIUsageMessages.DateRangeTooLong);
        }

        /// <summary>
        /// The summary accepts its four sort columns and refuses the usage list's CreatedAt.
        /// </summary>
        /// <param name="column">The sort column.</param>
        /// <param name="valid">Whether it is accepted.</param>
        [Theory]
        [InlineData("AccountName", true)]
        [InlineData("Requests", true)]
        [InlineData("Cost", false)]
        [InlineData("WeightedTokens", true)]
        [InlineData("CreatedAt", false)]
        public void Summary_SortColumn_IsWhitelisted(string column, bool valid)
        {
            var result = new AIUsageSummaryQueryDTOValidator().Validate(new AIUsageSummaryQueryDTO { DateFrom = _first, DateTo = _first.AddDays(1), SortBy = column });

            Assert.Equal(valid, result.IsValid);
        }

        /// <summary>
        /// The shared paging rules still apply to both queries.
        /// </summary>
        [Fact]
        public void Queries_PagingRulesApply()
        {
            Assert.Contains(new AIUsageQueryDTOValidator().Validate(new AIUsageQueryDTO { PageNumber = 0 }).Errors, error => error.ErrorMessage == ValidationMessages.PageNumberInvalid);
            Assert.Contains(new AIUsageSummaryQueryDTOValidator().Validate(new AIUsageSummaryQueryDTO { DateFrom = _first, DateTo = _first, PageSize = 101 }).Errors, error => error.ErrorMessage == ValidationMessages.PageSizeInvalid);
        }
    }
}
