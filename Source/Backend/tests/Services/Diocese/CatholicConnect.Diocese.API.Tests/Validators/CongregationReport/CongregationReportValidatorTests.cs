namespace CatholicConnect.Diocese.API.Tests.Validators.CongregationReport
{
    /// <summary>
    /// Tests for the Congregation Report validators (Religious Congregations RC9) and the portal report validators: the shared paging rules, the type (1 or 2), the presence (above
    /// zero), the status filters (1 or 2), the window of the assignments ending report (1 to 365 days, default 30), and the portal's refusal of a congregation type.
    /// </summary>
    public class CongregationReportValidatorTests
    {
        [Fact]
        public void Queries_Defaults_AreAccepted()
        {
            Assert.True(new CongregationSummaryQueryDTOValidator().Validate(new CongregationSummaryQueryDTO()).IsValid);
            Assert.True(new CongregationAwayQueryDTOValidator().Validate(new CongregationAwayQueryDTO()).IsValid);
            Assert.True(new CongregationAssignmentEndingQueryDTOValidator().Validate(new CongregationAssignmentEndingQueryDTO()).IsValid);
            Assert.True(new CongregationPlaceQueryDTOValidator().Validate(new CongregationPlaceQueryDTO()).IsValid);
            Assert.Equal(30, new CongregationAssignmentEndingQueryDTO().Days);
        }

        [Fact]
        public void Queries_AllFiltersAtTheirLimits_AreAccepted()
        {
            Assert.True(new CongregationSummaryQueryDTOValidator().Validate(new CongregationSummaryQueryDTO { CongregationType = 2, PresenceId = 1, Status = 2, PageSize = Constant.Paging.MaxPageSize, Search = "St", SortBy = "members" }).IsValid);
            Assert.True(new CongregationAwayQueryDTOValidator().Validate(new CongregationAwayQueryDTO { CongregationType = 1, Status = 1, IsAbroad = false }).IsValid);
            Assert.True(new CongregationAssignmentEndingQueryDTOValidator().Validate(new CongregationAssignmentEndingQueryDTO { Days = 1 }).IsValid);
            Assert.True(new CongregationAssignmentEndingQueryDTOValidator().Validate(new CongregationAssignmentEndingQueryDTO { Days = 365, Status = 2 }).IsValid);
            Assert.True(new CongregationPlaceQueryDTOValidator().Validate(new CongregationPlaceQueryDTO { IsActive = true, PresenceId = 8 }).IsValid);
        }

        [Theory]
        [InlineData((byte)0)]
        [InlineData((byte)3)]
        public void CongregationType_OutsideOneAndTwo_FailsWithTheFilterMessage(byte type)
        {
            var result = new CongregationPlaceQueryDTOValidator().Validate(new CongregationPlaceQueryDTO { CongregationType = type });

            Assert.Equal([DioceseMessages.ReportFilterInvalid], result.Errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-4)]
        public void PresenceId_NotAboveZero_Fails(int presenceId)
        {
            Assert.False(new CongregationAwayQueryDTOValidator().Validate(new CongregationAwayQueryDTO { PresenceId = presenceId }).IsValid);
        }

        [Theory]
        [InlineData((byte)0)]
        [InlineData((byte)3)]
        public void Status_OutsideOneAndTwo_FailsInEveryQuery(byte status)
        {
            Assert.False(new CongregationSummaryQueryDTOValidator().Validate(new CongregationSummaryQueryDTO { Status = status }).IsValid);
            Assert.False(new CongregationAwayQueryDTOValidator().Validate(new CongregationAwayQueryDTO { Status = status }).IsValid);
            Assert.False(new CongregationAssignmentEndingQueryDTOValidator().Validate(new CongregationAssignmentEndingQueryDTO { Status = status }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(366)]
        [InlineData(-1)]
        public void Days_OutsideTheWindow_FailsWithTheDaysMessage(int days)
        {
            var result = new CongregationAssignmentEndingQueryDTOValidator().Validate(new CongregationAssignmentEndingQueryDTO { Days = days });

            Assert.Equal([DioceseMessages.ReportDaysOutOfRange], result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void PagingRules_AreIncluded()
        {
            Assert.False(new CongregationSummaryQueryDTOValidator().Validate(new CongregationSummaryQueryDTO { PageNumber = 0 }).IsValid);
            Assert.False(new CongregationAwayQueryDTOValidator().Validate(new CongregationAwayQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
            Assert.False(new CongregationPlaceQueryDTOValidator().Validate(new CongregationPlaceQueryDTO { SortBy = "name; DROP TABLE x" }).IsValid);
            Assert.False(new CongregationAssignmentEndingQueryDTOValidator().Validate(new CongregationAssignmentEndingQueryDTO { Search = new string('a', Constant.Paging.MaxSearchLength + 1) }).IsValid);
        }
    }
}
