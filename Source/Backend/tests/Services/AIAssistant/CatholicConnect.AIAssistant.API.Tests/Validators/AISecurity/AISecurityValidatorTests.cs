namespace CatholicConnect.AIAssistant.API.Tests.Validators.AISecurity
{
    /// <summary>
    /// Tests for the AI Security validators: the list filters, the date range and the sort whitelist, the summary filters and the review input.
    /// </summary>
    public class AISecurityValidatorTests
    {
        private static List<string> Messages(FluentValidation.Results.ValidationResult result)
        {
            return [.. result.Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>
        /// The list query accepts every filter within its allowed values and each sort column of the whitelist.
        /// </summary>
        /// <param name="sort">The sort column.</param>
        [Theory]
        [InlineData("OccurredAt")]
        [InlineData("Severity")]
        [InlineData("Category")]
        [InlineData("TenantName")]
        [InlineData("UserName")]
        public void Query_AllowedSortColumns_AreValid(string sort)
        {
            var query = new AISecurityEventQueryDTO { Portal = "parish", Category = 1, Severity = 3, IsReviewed = false, FromDate = new DateTime(2026, 1, 1), ToDate = new DateTime(2026, 1, 31), SortBy = sort };

            Assert.True(new AISecurityEventQueryDTOValidator().Validate(query).IsValid);
        }

        /// <summary>
        /// A portal, category, severity, date range or sort column outside the allowed values is refused with its message; no filter at all is valid.
        /// </summary>
        [Fact]
        public void Query_BadValues_AreRefused()
        {
            var validator = new AISecurityEventQueryDTOValidator();

            Assert.True(validator.Validate(new AISecurityEventQueryDTO()).IsValid);
            Assert.Contains(AISecurityMessages.PortalInvalid, Messages(validator.Validate(new AISecurityEventQueryDTO { Portal = "event" })));
            Assert.Contains(AISecurityMessages.CategoryInvalid, Messages(validator.Validate(new AISecurityEventQueryDTO { Category = 0 })));
            Assert.Contains(AISecurityMessages.CategoryInvalid, Messages(validator.Validate(new AISecurityEventQueryDTO { Category = 11 })));
            Assert.Contains(AISecurityMessages.SeverityInvalid, Messages(validator.Validate(new AISecurityEventQueryDTO { Severity = 4 })));
            Assert.Contains(AISecurityMessages.DateRangeInvalid, Messages(validator.Validate(new AISecurityEventQueryDTO { FromDate = new DateTime(2026, 2, 1), ToDate = new DateTime(2026, 1, 1) })));
            Assert.Contains(ValidationMessages.SortByInvalid, Messages(validator.Validate(new AISecurityEventQueryDTO { SortBy = "MessageExcerpt" })));
            Assert.False(validator.Validate(new AISecurityEventQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }

        /// <summary>
        /// The same day for both ends of the range is valid (both days are included).
        /// </summary>
        [Fact]
        public void Query_SameDayRange_IsValid()
        {
            var day = new DateTime(2026, 5, 5);

            Assert.True(new AISecurityEventQueryDTOValidator().Validate(new AISecurityEventQueryDTO { FromDate = day.AddHours(13), ToDate = day }).IsValid);
            Assert.True(new AISecuritySummaryQueryDTOValidator().Validate(new AISecuritySummaryQueryDTO { FromDate = day, ToDate = day }).IsValid);
        }

        /// <summary>
        /// The summary query checks the portal and the date range.
        /// </summary>
        [Fact]
        public void Summary_BadValues_AreRefused()
        {
            var validator = new AISecuritySummaryQueryDTOValidator();

            Assert.True(validator.Validate(new AISecuritySummaryQueryDTO { Portal = "diocese" }).IsValid);
            Assert.Contains(AISecurityMessages.PortalInvalid, Messages(validator.Validate(new AISecuritySummaryQueryDTO { Portal = "x" })));
            Assert.Contains(AISecurityMessages.DateRangeInvalid, Messages(validator.Validate(new AISecuritySummaryQueryDTO { FromDate = new DateTime(2026, 2, 1), ToDate = new DateTime(2026, 1, 1) })));
        }

        /// <summary>
        /// The review needs a positive identifier and a note of at most 300 characters; it marks reviewed by default and the note is optional.
        /// </summary>
        [Fact]
        public void Review_IdAndNote_AreChecked()
        {
            var validator = new AISecurityReviewDTOValidator();

            Assert.True(new AISecurityReviewDTO().IsReviewed);
            Assert.True(validator.Validate(new AISecurityReviewDTO { Id = 5 }).IsValid);
            Assert.True(validator.Validate(new AISecurityReviewDTO { Id = 5, Note = new string('n', AISecurityLimits.NoteMaxLength) }).IsValid);
            Assert.Contains(AISecurityMessages.IdRequired, Messages(validator.Validate(new AISecurityReviewDTO { Id = 0 })));
            Assert.Contains(AISecurityMessages.NoteTooLong, Messages(validator.Validate(new AISecurityReviewDTO { Id = 5, Note = new string('n', AISecurityLimits.NoteMaxLength + 1) })));
        }
    }
}
