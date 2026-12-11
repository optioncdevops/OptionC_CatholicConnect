namespace CatholicConnect.Parish.API.Tests.Validators.ClusterDashboard
{
    /// <summary>
    /// Tests for <see cref="ClusterDashboardQueryDTOValidator"/>: both dates are required, the period runs forward and is at most ClusterDashboardLimits.MaxPeriodDays
    /// long, and a parish filter is a positive identifier.
    /// </summary>
    public class ClusterDashboardValidatorTests
    {
        private static readonly DateTime _from = new(2026, 1, 1);

        /// <summary>A period with a parish filter is valid.</summary>
        [Fact]
        public void Query_ValidPeriodAndParish_IsValid()
        {
            var result = new ClusterDashboardQueryDTOValidator().Validate(new ClusterDashboardQueryDTO { FilterParishId = 15, DateFrom = _from, DateTo = _from.AddMonths(11) });

            Assert.True(result.IsValid);
        }

        /// <summary>A one-day period (from equals to) without a filter is valid.</summary>
        [Fact]
        public void Query_SameDayWithoutFilter_IsValid()
        {
            var result = new ClusterDashboardQueryDTOValidator().Validate(new ClusterDashboardQueryDTO { DateFrom = _from, DateTo = _from });

            Assert.True(result.IsValid);
        }

        /// <summary>Missing dates answer their own required message.</summary>
        [Fact]
        public void Query_MissingDates_AnswerRequired()
        {
            var result = new ClusterDashboardQueryDTOValidator().Validate(new ClusterDashboardQueryDTO());

            Assert.Contains(result.Errors, error => error.ErrorMessage == ParishMessages.ClusterDashboardDateFromRequired);
            Assert.Contains(result.Errors, error => error.ErrorMessage == ParishMessages.ClusterDashboardDateToRequired);
            Assert.DoesNotContain(result.Errors, error => error.ErrorMessage == ParishMessages.ClusterDashboardDateRangeInvalid);
        }

        /// <summary>A period that ends before it starts is refused.</summary>
        [Fact]
        public void Query_ToBeforeFrom_IsInvalid()
        {
            var result = new ClusterDashboardQueryDTOValidator().Validate(new ClusterDashboardQueryDTO { DateFrom = _from, DateTo = _from.AddDays(-1) });

            Assert.Equal(ParishMessages.ClusterDashboardDateRangeInvalid, Assert.Single(result.Errors).ErrorMessage);
        }

        /// <summary>A period longer than the limit is refused; the limit itself is accepted.</summary>
        /// <param name="days">The length of the period in days after the first day.</param>
        /// <param name="valid">Whether the query is valid.</param>
        [Theory]
        [InlineData(ClusterDashboardLimits.MaxPeriodDays, true)]
        [InlineData(ClusterDashboardLimits.MaxPeriodDays + 1, false)]
        public void Query_PeriodLength_IsLimited(int days, bool valid)
        {
            var result = new ClusterDashboardQueryDTOValidator().Validate(new ClusterDashboardQueryDTO { DateFrom = _from, DateTo = _from.AddDays(days) });

            Assert.Equal(valid, result.IsValid);
            Assert.All(result.Errors, error => Assert.Equal(ParishMessages.ClusterDashboardDateRangeTooLong, error.ErrorMessage));
        }

        /// <summary>A parish filter that is not positive is refused.</summary>
        /// <param name="parishId">The filter.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(-4)]
        public void Query_ParishFilterNotPositive_IsInvalid(int parishId)
        {
            var result = new ClusterDashboardQueryDTOValidator().Validate(new ClusterDashboardQueryDTO { FilterParishId = parishId, DateFrom = _from, DateTo = _from });

            Assert.Equal(ParishMessages.ClusterDashboardParishInvalid, Assert.Single(result.Errors).ErrorMessage);
        }
    }
}
