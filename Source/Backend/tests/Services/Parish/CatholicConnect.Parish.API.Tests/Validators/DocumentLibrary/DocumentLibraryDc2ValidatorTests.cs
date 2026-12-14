namespace CatholicConnect.Parish.API.Tests.Validators.DocumentLibrary
{
    /// <summary>
    /// Tests for the phase DC2 document library validators: the due-date reminder needs a tag and its date; the who-viewed query needs a positive document, an
    /// activity type of 1 or 2 and its sort whitelist; the activity report needs both days, the end on or after the start, at most 366 days and its sort
    /// whitelist; the expiring query sorts by expireOn or title; a given category is positive.
    /// </summary>
    public class DocumentLibraryDc2ValidatorTests
    {
        /// <summary>Gets the accepted sort keys of the who-viewed list.</summary>
        public static TheoryData<string> ActivitySorts { get; } = [DocumentLimits.ActivitySortByCreatedAt, DocumentLimits.ActivitySortByUserName, DocumentLimits.ActivitySortByActivityType];

        /// <summary>Gets the accepted sort keys of the activity report.</summary>
        public static TheoryData<string> ReportSorts { get; } =
        [
            DocumentLimits.ReportSortByPreviews, DocumentLimits.ReportSortByDownloads, DocumentLimits.ReportSortByUsers, DocumentLimits.SortByTitle,
            DocumentLimits.SortByCategory, DocumentLimits.ReportSortByLastActivity
        ];

        /// <summary>A valid report query of November 2026.</summary>
        /// <returns>The query.</returns>
        private static DocumentActivityReportQueryDTO November()
        {
            return new DocumentActivityReportQueryDTO { StartDate = new DateTime(2026, 11, 1), EndDate = new DateTime(2026, 11, 30) };
        }

        /// <summary>The messages of the report validator.</summary>
        /// <param name="input">The query.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(DocumentActivityReportQueryDTO input)
        {
            return [.. new DocumentActivityReportQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of the who-viewed validator.</summary>
        /// <param name="input">The query.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(DocumentActivityQueryDTO input)
        {
            return [.. new DocumentActivityQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A Link document form that asks for the due-date reminder.</summary>
        /// <param name="tag">The tag.</param>
        /// <param name="date">The tag date (the due date).</param>
        /// <returns>The form.</returns>
        private static DocumentDTO Link(string? tag, DateTime? date)
        {
            return new DocumentDTO { CategoryId = 1, Title = "Registration", AccessMode = DocumentLimits.AccessModeLink, LinkUrl = "/events", TagText = tag, TagDate = date, RemindDue = true };
        }

        /// <summary>The reminder passes with a tag and its date and fails without either.</summary>
        [Fact]
        public void RemindDue_NeedsTheTagAndItsDate()
        {
            var validator = new DocumentDTOValidator();

            Assert.True(validator.Validate(Link("Due", new DateTime(2026, 12, 20))).IsValid);
            Assert.Equal([ParishMessages.DocumentRemindDueNeedsTagDate], validator.Validate(Link("Due", null)).Errors.Select(error => error.ErrorMessage));
            Assert.Contains(ParishMessages.DocumentRemindDueNeedsTagDate, validator.Validate(Link(null, null)).Errors.Select(error => error.ErrorMessage));
            Assert.True(validator.Validate(new DocumentDTO { CategoryId = 1, Title = "Events", AccessMode = DocumentLimits.AccessModeLink, LinkUrl = "/events", NotifyParishioners = true }).IsValid);
        }

        /// <summary>The who-viewed query passes with a document and each whitelisted sort.</summary>
        /// <param name="sortBy">The sort key.</param>
        [Theory]
        [MemberData(nameof(ActivitySorts))]
        public void Activity_Whitelisted_Passes(string sortBy)
        {
            Assert.Empty(Messages(new DocumentActivityQueryDTO { DocumentId = 4, SortBy = sortBy, ActivityType = DocumentLimits.ActivityDownload }));
        }

        /// <summary>The who-viewed query refuses a missing document, an unknown type and an unknown sort.</summary>
        [Fact]
        public void Activity_Invalid_Fails()
        {
            Assert.Equal([ParishMessages.DocumentInvalid], Messages(new DocumentActivityQueryDTO()));
            Assert.Equal([ParishMessages.DocumentActivityTypeInvalid], Messages(new DocumentActivityQueryDTO { DocumentId = 4, ActivityType = 3 }));
            Assert.Equal([ValidationMessages.SortByInvalid], Messages(new DocumentActivityQueryDTO { DocumentId = 4, SortBy = "title" }));
        }

        /// <summary>The report passes for a period and each whitelisted sort.</summary>
        /// <param name="sortBy">The sort key.</param>
        [Theory]
        [MemberData(nameof(ReportSorts))]
        public void Report_Whitelisted_Passes(string sortBy)
        {
            var query = November();
            query.SortBy = sortBy;

            Assert.Empty(Messages(query));
        }

        /// <summary>The report takes a single day and a period of exactly 366 days, and refuses one more day.</summary>
        [Fact]
        public void Report_RangeLimits()
        {
            Assert.Empty(Messages(new DocumentActivityReportQueryDTO { StartDate = new DateTime(2026, 11, 1), EndDate = new DateTime(2026, 11, 1) }));
            Assert.Empty(Messages(new DocumentActivityReportQueryDTO { StartDate = new DateTime(2026, 1, 1), EndDate = new DateTime(2027, 1, 1) }));
            Assert.Equal([ParishMessages.DocumentReportRangeTooLong], Messages(new DocumentActivityReportQueryDTO { StartDate = new DateTime(2026, 1, 1), EndDate = new DateTime(2027, 1, 2) }));
        }

        /// <summary>The report refuses missing days, an end before the start, an unknown sort and a category that is not positive.</summary>
        [Fact]
        public void Report_Invalid_Fails()
        {
            Assert.Equal([ParishMessages.DocumentReportStartRequired, ParishMessages.DocumentReportEndRequired], Messages(new DocumentActivityReportQueryDTO()));
            Assert.Equal([ParishMessages.DocumentReportEndRequired], Messages(new DocumentActivityReportQueryDTO { StartDate = new DateTime(2026, 11, 1) }));
            Assert.Equal([ParishMessages.DocumentReportEndBeforeStart], Messages(new DocumentActivityReportQueryDTO { StartDate = new DateTime(2026, 11, 2), EndDate = new DateTime(2026, 11, 1) }));
            var sorted = November();
            sorted.SortBy = "expireOn";
            Assert.Equal([ValidationMessages.SortByInvalid], Messages(sorted));
            var category = November();
            category.CategoryId = 0;
            Assert.Equal([ParishMessages.DocumentCategoryInvalid], Messages(category));
        }

        /// <summary>The expiring query sorts by expireOn or title and refuses anything else and a category that is not positive.</summary>
        [Fact]
        public void Expiring_Rules()
        {
            var validator = new ExpiringDocumentQueryDTOValidator();

            Assert.True(validator.Validate(new ExpiringDocumentQueryDTO()).IsValid);
            Assert.True(validator.Validate(new ExpiringDocumentQueryDTO { SortBy = DocumentLimits.ExpiringSortByExpireOn, CategoryId = 2 }).IsValid);
            Assert.True(validator.Validate(new ExpiringDocumentQueryDTO { SortBy = DocumentLimits.SortByTitle }).IsValid);
            Assert.Equal([ValidationMessages.SortByInvalid], validator.Validate(new ExpiringDocumentQueryDTO { SortBy = "previews" }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.DocumentCategoryInvalid], validator.Validate(new ExpiringDocumentQueryDTO { CategoryId = -1 }).Errors.Select(error => error.ErrorMessage));
        }
    }
}
