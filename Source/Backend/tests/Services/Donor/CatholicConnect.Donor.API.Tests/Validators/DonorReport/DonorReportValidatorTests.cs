namespace CatholicConnect.Donor.API.Tests.Validators.DonorReport
{
    /// <summary>
    /// Tests of the Donor List and Top Donor validators: the date order, the sortBy lists, the state, the donor status, the ranges and the
    /// paging rules.
    /// </summary>
    public class DonorReportValidatorTests
    {
        /// <summary>A full Donor List query is valid.</summary>
        [Fact]
        public void DonorList_Valid_Passes()
        {
            var query = new DonorReportQueryDTO { StateId = 33, DonorStatus = 0, EventsFrom = 1, EventsTo = 5, AmountFrom = 100m, AmountTo = 200m, AssociationYears = 0, DateFrom = new DateTime(2024, 1, 1), DateTo = new DateTime(2024, 1, 1), SortBy = "amount" };

            Assert.True(new DonorReportQueryDTOValidator().Validate(query).IsValid);
            Assert.True(new DonorReportQueryDTOValidator().Validate(new DonorReportQueryDTO()).IsValid);
        }

        /// <summary>Each failing Donor List rule answers its message.</summary>
        /// <param name="field">The case.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData("dates", DonorMessages.ReportDateRangeInvalid)]
        [InlineData("sort", DonorMessages.ReportSortInvalid)]
        [InlineData("state", DonorMessages.StateInvalid)]
        [InlineData("status", DonorMessages.ReportDonorStatusInvalid)]
        [InlineData("events", DonorMessages.ReportRangeInvalid)]
        [InlineData("eventsNegative", DonorMessages.ReportRangeInvalid)]
        [InlineData("amount", DonorMessages.ReportRangeInvalid)]
        [InlineData("amountNegative", DonorMessages.ReportRangeInvalid)]
        [InlineData("association", DonorMessages.ReportRangeInvalid)]
        public void DonorList_Invalid_AnswersItsMessage(string field, string message)
        {
            var query = new DonorReportQueryDTO();
            query.DateFrom = field == "dates" ? new DateTime(2024, 2, 1) : null;
            query.DateTo = field == "dates" ? new DateTime(2024, 1, 31) : null;
            query.SortBy = field == "sort" ? "gender" : null;
            query.StateId = field == "state" ? 0 : null;
            query.DonorStatus = field == "status" ? 2 : null;
            query.EventsFrom = field == "events" ? 6 : null;
            query.EventsTo = field is "events" ? 5 : field == "eventsNegative" ? -1 : null;
            query.AmountFrom = field == "amount" ? 500m : field == "amountNegative" ? -1m : null;
            query.AmountTo = field == "amount" ? 100m : null;
            query.AssociationYears = field == "association" ? ReportLimits.AssociationYearsMax + 1 : null;

            Assert.Equal(message, Assert.Single(new DonorReportQueryDTOValidator().Validate(query).Errors).ErrorMessage);
        }

        /// <summary>The Top Donor query takes its sorts and the paging rules.</summary>
        [Fact]
        public void TopDonors_Rules_AreChecked()
        {
            Assert.True(new TopDonorQueryDTOValidator().Validate(new TopDonorQueryDTO { SortBy = "gifts", SortDescending = true }).IsValid);
            Assert.Equal(DonorMessages.ReportSortInvalid, Assert.Single(new TopDonorQueryDTOValidator().Validate(new TopDonorQueryDTO { SortBy = "amount" }).Errors).ErrorMessage);
            Assert.False(new TopDonorQueryDTOValidator().Validate(new TopDonorQueryDTO { PageSize = 101 }).IsValid);
        }
    }
}
