namespace CatholicConnect.Diocese.API.Tests.Validators.Report
{
    /// <summary>
    /// Tests for the report validators: the shared paging rules, the filter identifiers and the date range of the pastor transfer report (both dates or neither, the end not before the start).
    /// </summary>
    public class ReportValidatorTests
    {
        private static string[] Messages(PastorTransferReportQueryDTO input)
        {
            return [.. new PastorTransferReportQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void ReportQuery_DefaultsAndTheLimits_AreAccepted()
        {
            Assert.True(new ReportQueryDTOValidator().Validate(new ReportQueryDTO()).IsValid);
            Assert.True(new ReportQueryDTOValidator().Validate(new ReportQueryDTO { PageNumber = 1, PageSize = Constant.Paging.MaxPageSize, Search = "St", SortBy = "city" }).IsValid);
        }

        [Fact]
        public void ReportQuery_PageNumberZero_Fails()
        {
            Assert.False(new ReportQueryDTOValidator().Validate(new ReportQueryDTO { PageNumber = 0 }).IsValid);
        }

        [Fact]
        public void ReportQuery_PageSizeAboveTheMaximum_Fails()
        {
            Assert.False(new ReportQueryDTOValidator().Validate(new ReportQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }

        [Fact]
        public void ReportQuery_SortByWithSqlText_Fails()
        {
            Assert.False(new ReportQueryDTOValidator().Validate(new ReportQueryDTO { SortBy = "name; DROP TABLE x" }).IsValid);
        }

        [Fact]
        public void ReportQuery_SearchLongerThanTheMaximum_Fails()
        {
            Assert.False(new ReportQueryDTOValidator().Validate(new ReportQueryDTO { Search = new string('a', Constant.Paging.MaxSearchLength + 1) }).IsValid);
        }

        [Fact]
        public void InstituteMemberQuery_InstituteIdMayBeNullOrPositive()
        {
            Assert.True(new InstituteMemberReportQueryDTOValidator().Validate(new InstituteMemberReportQueryDTO()).IsValid);
            Assert.True(new InstituteMemberReportQueryDTOValidator().Validate(new InstituteMemberReportQueryDTO { InstituteId = 3 }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-4)]
        public void InstituteMemberQuery_InstituteIdZeroOrNegative_FailsWithFilterInvalid(int instituteId)
        {
            var errors = new InstituteMemberReportQueryDTOValidator().Validate(new InstituteMemberReportQueryDTO { InstituteId = instituteId }).Errors;

            Assert.Equal([DioceseMessages.ReportFilterInvalid], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void PastorTransferQuery_NoFilters_IsAccepted()
        {
            Assert.Empty(Messages(new PastorTransferReportQueryDTO()));
        }

        [Fact]
        public void PastorTransferQuery_ParishAndAValidRange_IsAccepted()
        {
            Assert.Empty(Messages(new PastorTransferReportQueryDTO { ParishId = 2, FromDate = new DateTime(2026, 1, 1), ToDate = new DateTime(2026, 1, 1) }));
        }

        [Fact]
        public void PastorTransferQuery_ParishZero_FailsWithFilterInvalid()
        {
            Assert.Equal([DioceseMessages.ReportFilterInvalid], Messages(new PastorTransferReportQueryDTO { ParishId = 0 }));
        }

        [Fact]
        public void PastorTransferQuery_OnlyFromDate_FailsWithRangeIncomplete()
        {
            Assert.Equal([DioceseMessages.ReportRangeIncomplete], Messages(new PastorTransferReportQueryDTO { FromDate = new DateTime(2026, 1, 1) }));
        }

        [Fact]
        public void PastorTransferQuery_OnlyToDate_FailsWithRangeIncomplete()
        {
            Assert.Equal([DioceseMessages.ReportRangeIncomplete], Messages(new PastorTransferReportQueryDTO { ToDate = new DateTime(2026, 1, 1) }));
        }

        [Fact]
        public void PastorTransferQuery_EndBeforeStart_FailsWithRangeInverted()
        {
            Assert.Equal([DioceseMessages.ReportRangeInverted], Messages(new PastorTransferReportQueryDTO { FromDate = new DateTime(2026, 6, 1), ToDate = new DateTime(2026, 5, 31) }));
        }

        [Fact]
        public void PastorTransferQuery_SharedPagingRulesApply()
        {
            Assert.False(new PastorTransferReportQueryDTOValidator().Validate(new PastorTransferReportQueryDTO { PageSize = 0 }).IsValid);
        }
    }
}
