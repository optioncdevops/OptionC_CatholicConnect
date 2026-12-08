namespace CatholicConnect.JobPortal.API.Tests.Validators.Report
{
    /// <summary>
    /// Tests for the report validators (PHASE.md D9-17, U9-03): every limit (state, status, mode, dates reversed, the interview range of 366 / 367 days, page
    /// size 50 / 51, the sort lists, search 100 / 101 after trimming) with the message the frontend previews.
    /// </summary>
    public class ReportValidatorsTests
    {
        private static readonly DateTime _day = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);

        [Fact]
        public void JobReport_ValidQuery_Passes()
        {
            Assert.True(new JobReportQueryDTOValidator().Validate(new JobReportQueryDTO { State = 4, PostedFrom = _day, PostedTo = _day, SortBy = "4", PageSize = 50, Search = new string('a', 100) }).IsValid);
            Assert.True(new JobReportQueryDTOValidator().Validate(new JobReportQueryDTO()).IsValid);
        }

        [Theory]
        [InlineData(0, null, null, null, 20, 0, "Choose a state from the list.")]
        [InlineData(5, null, null, null, 20, 0, "Choose a state from the list.")]
        [InlineData(null, 2, 1, null, 20, 0, "Posted To must be on or after Posted From.")]
        [InlineData(null, null, null, "5", 20, 0, "Choose a sort from the list.")]
        [InlineData(null, null, null, null, 51, 0, "Page size must be between 1 and 50.")]
        [InlineData(null, null, null, null, 20, 101, "Search text is too long.")]
        public void JobReport_BrokenRule_FailsWithItsMessage(int? state, int? fromDay, int? toDay, string? sortBy, int pageSize, int searchLength, string message)
        {
            var query = new JobReportQueryDTO { State = state, PostedFrom = fromDay.HasValue ? _day.AddDays(fromDay.Value) : null, PostedTo = toDay.HasValue ? _day.AddDays(toDay.Value) : null, SortBy = sortBy, PageSize = pageSize, Search = searchLength > 0 ? " " + new string('a', searchLength) + " " : null };

            var result = new JobReportQueryDTOValidator().Validate(query);

            Assert.Contains(message, result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void ApplicantReport_ValidQuery_Passes()
        {
            Assert.True(new ApplicantReportQueryDTOValidator().Validate(new ApplicantReportQueryDTO { JobId = 1, Status = 5, AppliedFrom = _day, AppliedTo = _day.AddDays(1), NotQualified = true, SortBy = "4" }).IsValid);
        }

        [Theory]
        [InlineData(0, null, 0, 0, null, "Choose a job from the list.")]
        [InlineData(null, 0, 0, 0, null, "Choose a status from the list.")]
        [InlineData(null, 6, 0, 0, null, "Choose a status from the list.")]
        [InlineData(null, null, 3, 2, null, "Applied To must be on or after Applied From.")]
        [InlineData(null, null, 0, 0, "9", "Choose a sort from the list.")]
        public void ApplicantReport_BrokenRule_FailsWithItsMessage(int? jobId, int? status, int fromDay, int toDay, string? sortBy, string message)
        {
            var query = new ApplicantReportQueryDTO { JobId = jobId, Status = status, AppliedFrom = _day.AddDays(fromDay), AppliedTo = _day.AddDays(toDay), SortBy = sortBy };

            Assert.Contains(message, new ApplicantReportQueryDTOValidator().Validate(query).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void InterviewReport_366Days_Passes_And367Fails()
        {
            Assert.True(new InterviewReportQueryDTOValidator().Validate(new InterviewReportQueryDTO { StartsFrom = _day, StartsTo = _day.AddDays(366), Status = 4, Mode = 3, SortBy = "3" }).IsValid);
            Assert.Equal(["Starts To must be at most 366 days after Starts From."], new InterviewReportQueryDTOValidator().Validate(new InterviewReportQueryDTO { StartsFrom = _day, StartsTo = _day.AddDays(367) }).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void InterviewReport_MissingOrReversedRange_FailsWithItsMessages()
        {
            Assert.Equal(["Starts From is required.", "Starts To is required."], new InterviewReportQueryDTOValidator().Validate(new InterviewReportQueryDTO()).Errors.Select(error => error.ErrorMessage));
            Assert.Equal(["Starts To must be on or after Starts From."], new InterviewReportQueryDTOValidator().Validate(new InterviewReportQueryDTO { StartsFrom = _day.AddDays(1), StartsTo = _day }).Errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData(0, null, null, "Choose a job from the list.")]
        [InlineData(null, 5, null, "Choose a status from the list.")]
        [InlineData(null, null, 4, "Choose a mode from the list.")]
        [InlineData(null, null, 0, "Choose a mode from the list.")]
        public void InterviewReport_BrokenFilter_FailsWithItsMessage(int? jobId, int? status, int? mode, string message)
        {
            var query = new InterviewReportQueryDTO { StartsFrom = _day, StartsTo = _day, JobId = jobId, Status = status, Mode = mode };

            Assert.Contains(message, new InterviewReportQueryDTOValidator().Validate(query).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void InterviewReport_SortFourIsRefused()
        {
            Assert.Contains("Choose a sort from the list.", new InterviewReportQueryDTOValidator().Validate(new InterviewReportQueryDTO { StartsFrom = _day, StartsTo = _day, SortBy = "4" }).Errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData("9999-12-31")]
        [InlineData("1999-12-31")]
        public void JobReport_DateOutsideTheBounds_FailsNamingTheField(string date)
        {
            var day = DateTime.Parse(date, CultureInfo.InvariantCulture);

            var messages = new JobReportQueryDTOValidator().Validate(new JobReportQueryDTO { PostedFrom = day, PostedTo = day }).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([ReportMessages.PostedFromOutOfRange, ReportMessages.PostedToOutOfRange], messages);
            Assert.Equal("Posted From must be between 2000-01-01 and 2100-12-31.", ReportMessages.PostedFromOutOfRange);
        }

        [Theory]
        [InlineData("9999-12-31")]
        [InlineData("1999-12-31")]
        public void ApplicantReport_DateOutsideTheBounds_FailsNamingTheField(string date)
        {
            var day = DateTime.Parse(date, CultureInfo.InvariantCulture);

            var messages = new ApplicantReportQueryDTOValidator().Validate(new ApplicantReportQueryDTO { AppliedFrom = day, AppliedTo = day }).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([ReportMessages.AppliedFromOutOfRange, ReportMessages.AppliedToOutOfRange], messages);
        }

        [Fact]
        public void InterviewReport_DateOutsideTheBounds_FailsNamingTheField()
        {
            var late = new DateTime(9999, 12, 31, 0, 0, 0, DateTimeKind.Unspecified);

            var both = new InterviewReportQueryDTOValidator().Validate(new InterviewReportQueryDTO { StartsFrom = late, StartsTo = late }).Errors.Select(error => error.ErrorMessage);
            var toOnly = new InterviewReportQueryDTOValidator().Validate(new InterviewReportQueryDTO { StartsFrom = ReportLimits.DateMax, StartsTo = late }).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([ReportMessages.StartsFromOutOfRange, ReportMessages.StartsToOutOfRange], both);
            Assert.Contains(ReportMessages.StartsToOutOfRange, toOnly);
            Assert.DoesNotContain(ReportMessages.StartsFromOutOfRange, toOnly);
        }

        [Fact]
        public void Reports_DatesAtTheBounds_Pass()
        {
            Assert.Equal(new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Unspecified), ReportLimits.DateMin);
            Assert.Equal(new DateTime(2100, 12, 31, 0, 0, 0, DateTimeKind.Unspecified), ReportLimits.DateMax);
            Assert.True(new JobReportQueryDTOValidator().Validate(new JobReportQueryDTO { PostedFrom = ReportLimits.DateMin, PostedTo = ReportLimits.DateMax }).IsValid);
            Assert.True(new ApplicantReportQueryDTOValidator().Validate(new ApplicantReportQueryDTO { AppliedFrom = ReportLimits.DateMin, AppliedTo = ReportLimits.DateMax }).IsValid);
            Assert.True(new InterviewReportQueryDTOValidator().Validate(new InterviewReportQueryDTO { StartsFrom = ReportLimits.DateMax.AddDays(-366), StartsTo = ReportLimits.DateMax }).IsValid);
            Assert.True(new InterviewReportQueryDTOValidator().Validate(new InterviewReportQueryDTO { StartsFrom = ReportLimits.DateMin, StartsTo = ReportLimits.DateMin.AddDays(366) }).IsValid);
        }
    }
}
