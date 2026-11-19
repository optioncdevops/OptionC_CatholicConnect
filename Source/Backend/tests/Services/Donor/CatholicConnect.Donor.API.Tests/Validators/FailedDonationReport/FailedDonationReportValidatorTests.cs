namespace CatholicConnect.Donor.API.Tests.Validators.FailedDonationReport
{
    /// <summary>
    /// Tests of FailedDonationReportQueryDTOValidator: the tab, the sortBy list, the date order and the paging rules.
    /// </summary>
    public class FailedDonationReportValidatorTests
    {
        /// <summary>Valid queries pass; each failing rule answers its message.</summary>
        [Fact]
        public void Rules_AreChecked()
        {
            Assert.True(new FailedDonationReportQueryDTOValidator().Validate(new FailedDonationReportQueryDTO { ListKind = ReportLimits.ListCheque, SortBy = "donor", DateFrom = new DateTime(2024, 1, 1), DateTo = new DateTime(2024, 3, 1) }).IsValid);
            Assert.Equal(DonorMessages.FailedListInvalid, Assert.Single(new FailedDonationReportQueryDTOValidator().Validate(new FailedDonationReportQueryDTO { ListKind = 3 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ReportSortInvalid, Assert.Single(new FailedDonationReportQueryDTOValidator().Validate(new FailedDonationReportQueryDTO { SortBy = "event" }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ReportDateRangeInvalid, Assert.Single(new FailedDonationReportQueryDTOValidator().Validate(new FailedDonationReportQueryDTO { DateFrom = new DateTime(2024, 3, 2), DateTo = new DateTime(2024, 3, 1) }).Errors).ErrorMessage);
            Assert.False(new FailedDonationReportQueryDTOValidator().Validate(new FailedDonationReportQueryDTO { PageSize = 0 }).IsValid);
        }
    }
}
