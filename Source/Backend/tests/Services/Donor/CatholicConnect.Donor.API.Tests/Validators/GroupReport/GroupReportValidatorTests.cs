namespace CatholicConnect.Donor.API.Tests.Validators.GroupReport
{
    /// <summary>
    /// Tests of GroupReportQueryDTOValidator: the group, the sortBy list and the paging rules.
    /// </summary>
    public class GroupReportValidatorTests
    {
        /// <summary>Valid queries pass; each failing rule answers its message.</summary>
        [Fact]
        public void Rules_AreChecked()
        {
            Assert.True(new GroupReportQueryDTOValidator().Validate(new GroupReportQueryDTO()).IsValid);
            Assert.True(new GroupReportQueryDTOValidator().Validate(new GroupReportQueryDTO { GroupId = 3, SortBy = "inactive", SortDescending = true }).IsValid);
            Assert.Equal(DonorMessages.ReportGroupInvalid, Assert.Single(new GroupReportQueryDTOValidator().Validate(new GroupReportQueryDTO { GroupId = 0 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ReportSortInvalid, Assert.Single(new GroupReportQueryDTOValidator().Validate(new GroupReportQueryDTO { SortBy = "purpose" }).Errors).ErrorMessage);
            Assert.False(new GroupReportQueryDTOValidator().Validate(new GroupReportQueryDTO { Search = new string('a', Constant.Paging.MaxSearchLength + 1) }).IsValid);
        }
    }
}
