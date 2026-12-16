namespace CatholicConnect.AIAssistant.API.Tests.Validators.AIFeedback
{
    /// <summary>
    /// Tests for the AI Feedback validators: the summary and the ratings list need a date range of at most 400 days, the rating is 1 or 2, the kind is 1 or 2, the portal is diocese or parish, the question
    /// status is 1, 2 or 3 and every sort column is on its whitelist.
    /// </summary>
    public class AIFeedbackValidatorTests
    {
        private static readonly DateTime _day = new(2026, 3, 1);

        private static List<string> Messages(FluentValidation.Results.ValidationResult result)
        {
            return [.. result.Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>
        /// The summary accepts a range, a kind and a portal and refuses a missing, reversed or too long range and a kind or portal outside the allowed values.
        /// </summary>
        [Fact]
        public void Summary_Values_AreChecked()
        {
            var validator = new AIFeedbackSummaryQueryDTOValidator();

            Assert.True(validator.Validate(new AIFeedbackSummaryQueryDTO { DateFrom = _day, DateTo = _day, TenantType = 2, Portal = "parish" }).IsValid);
            Assert.True(validator.Validate(new AIFeedbackSummaryQueryDTO { DateFrom = _day, DateTo = _day.AddDays(AIUsageLimits.MaxRangeDays - 1) }).IsValid);
            Assert.Contains(AIUsageMessages.DateRangeRequired, Messages(validator.Validate(new AIFeedbackSummaryQueryDTO())));
            Assert.Contains(AIUsageMessages.DateRangeRequired, Messages(validator.Validate(new AIFeedbackSummaryQueryDTO { DateFrom = _day })));
            Assert.Contains(AIUsageMessages.DateRangeInvalid, Messages(validator.Validate(new AIFeedbackSummaryQueryDTO { DateFrom = _day.AddDays(1), DateTo = _day })));
            Assert.Contains(AIUsageMessages.DateRangeTooLong, Messages(validator.Validate(new AIFeedbackSummaryQueryDTO { DateFrom = _day, DateTo = _day.AddDays(AIUsageLimits.MaxRangeDays) })));
            Assert.Contains(AICustomerMessages.TenantTypeInvalid, Messages(validator.Validate(new AIFeedbackSummaryQueryDTO { DateFrom = _day, DateTo = _day, TenantType = 0 })));
            Assert.Contains(AISecurityMessages.PortalInvalid, Messages(validator.Validate(new AIFeedbackSummaryQueryDTO { DateFrom = _day, DateTo = _day, Portal = "event" })));
        }

        /// <summary>
        /// The ratings list accepts every filter within its allowed values and each sort column of the whitelist.
        /// </summary>
        /// <param name="sort">The sort column.</param>
        [Theory]
        [InlineData("CreatedAt")]
        [InlineData("CustomerName")]
        [InlineData("Rating")]
        public void List_AllowedValues_AreValid(string sort)
        {
            var query = new AIFeedbackListQueryDTO { DateFrom = _day, DateTo = _day.AddDays(10), Rating = 2, TenantType = 1, Portal = "diocese", WithComment = true, Search = "St", SortBy = sort };

            Assert.True(new AIFeedbackListQueryDTOValidator().Validate(query).IsValid);
        }

        /// <summary>
        /// The ratings list refuses a missing or bad range, a rating, kind or portal outside the allowed values and a sort column that is not on the whitelist.
        /// </summary>
        [Fact]
        public void List_BadValues_AreRefused()
        {
            var validator = new AIFeedbackListQueryDTOValidator();

            Assert.Contains(AIUsageMessages.DateRangeRequired, Messages(validator.Validate(new AIFeedbackListQueryDTO())));
            Assert.Contains(AIUsageMessages.DateRangeInvalid, Messages(validator.Validate(new AIFeedbackListQueryDTO { DateFrom = _day.AddDays(1), DateTo = _day })));
            Assert.Contains(AIUsageMessages.DateRangeTooLong, Messages(validator.Validate(new AIFeedbackListQueryDTO { DateFrom = _day, DateTo = _day.AddDays(AIUsageLimits.MaxRangeDays) })));
            Assert.Contains(AIFeedbackMessages.RatingInvalid, Messages(validator.Validate(new AIFeedbackListQueryDTO { DateFrom = _day, DateTo = _day, Rating = 0 })));
            Assert.Contains(AIFeedbackMessages.RatingInvalid, Messages(validator.Validate(new AIFeedbackListQueryDTO { DateFrom = _day, DateTo = _day, Rating = 3 })));
            Assert.Contains(AICustomerMessages.TenantTypeInvalid, Messages(validator.Validate(new AIFeedbackListQueryDTO { DateFrom = _day, DateTo = _day, TenantType = 3 })));
            Assert.Contains(AISecurityMessages.PortalInvalid, Messages(validator.Validate(new AIFeedbackListQueryDTO { DateFrom = _day, DateTo = _day, Portal = "x" })));
            Assert.Contains(ValidationMessages.SortByInvalid, Messages(validator.Validate(new AIFeedbackListQueryDTO { DateFrom = _day, DateTo = _day, SortBy = "Comment" })));
            Assert.False(validator.Validate(new AIFeedbackListQueryDTO { DateFrom = _day, DateTo = _day, PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }

        /// <summary>
        /// The question list accepts no filter at all, each status and each sort column of the whitelist.
        /// </summary>
        /// <param name="status">The status filter.</param>
        /// <param name="sort">The sort column.</param>
        [Theory]
        [InlineData(1, "LastAskedAt")]
        [InlineData(2, "ThumbsDownCount")]
        [InlineData(3, "ThumbsUpCount")]
        [InlineData(null, "AskCount")]
        public void QuestionList_AllowedValues_AreValid(int? status, string sort)
        {
            var validator = new AIFeedbackQuestionListQueryDTOValidator();

            Assert.True(validator.Validate(new AIFeedbackQuestionListQueryDTO()).IsValid);
            Assert.True(validator.Validate(new AIFeedbackQuestionListQueryDTO { Portal = "parish", Status = status, Search = "How", SortBy = sort }).IsValid);
        }

        /// <summary>
        /// The question list refuses a portal, a status or a sort column outside the allowed values.
        /// </summary>
        [Fact]
        public void QuestionList_BadValues_AreRefused()
        {
            var validator = new AIFeedbackQuestionListQueryDTOValidator();

            Assert.Contains(AISecurityMessages.PortalInvalid, Messages(validator.Validate(new AIFeedbackQuestionListQueryDTO { Portal = "event" })));
            Assert.Contains(AIFeedbackMessages.StatusInvalid, Messages(validator.Validate(new AIFeedbackQuestionListQueryDTO { Status = 0 })));
            Assert.Contains(AIFeedbackMessages.StatusInvalid, Messages(validator.Validate(new AIFeedbackQuestionListQueryDTO { Status = 4 })));
            Assert.Contains(ValidationMessages.SortByInvalid, Messages(validator.Validate(new AIFeedbackQuestionListQueryDTO { SortBy = "SampleAnswer" })));
            Assert.False(validator.Validate(new AIFeedbackQuestionListQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }
    }
}
