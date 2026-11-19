namespace CatholicConnect.Donor.API.Tests.Validators.DonationReport
{
    /// <summary>
    /// Tests of the donation report validators: the tab, the donor type, the event, event status and category filters, the required family
    /// group and donor, the sortBy lists (the grouped reports ignore sortBy) and the date order.
    /// </summary>
    public class DonationReportValidatorTests
    {
        /// <summary>Valid queries pass; the grouped reports accept any sortBy (their order is fixed).</summary>
        [Fact]
        public void Valid_Queries_Pass()
        {
            Assert.True(new EventBasedReportQueryDTOValidator().Validate(new EventBasedReportQueryDTO { Kind = 2, DonorTypeId = 2, EventId = 21, EventStatusId = 3, SortBy = "event" }).IsValid);
            Assert.True(new OrganizationBasedReportQueryDTOValidator().Validate(new OrganizationBasedReportQueryDTO { CategoryId = 41, SortBy = "donor" }).IsValid);
            Assert.True(new FamilyReportQueryDTOValidator().Validate(new FamilyReportQueryDTO { GroupId = 3, SortBy = "amount" }).IsValid);
            Assert.True(new IndividualReportQueryDTOValidator().Validate(new IndividualReportQueryDTO { DonorId = 7, SortBy = "event" }).IsValid);
        }

        /// <summary>Each failing rule answers its message.</summary>
        [Fact]
        public void Invalid_Queries_AnswerTheirMessages()
        {
            Assert.Equal(DonorMessages.DonationTypeInvalid, Assert.Single(new EventBasedReportQueryDTOValidator().Validate(new EventBasedReportQueryDTO { Kind = 3 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.DonorTypeInvalid, Assert.Single(new EventBasedReportQueryDTOValidator().Validate(new EventBasedReportQueryDTO { DonorTypeId = 0 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.EventFilterInvalid, Assert.Single(new EventBasedReportQueryDTOValidator().Validate(new EventBasedReportQueryDTO { EventId = 0 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ReportEventStatusInvalid, Assert.Single(new EventBasedReportQueryDTOValidator().Validate(new EventBasedReportQueryDTO { EventStatusId = 5 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ReportDateRangeInvalid, Assert.Single(new EventBasedReportQueryDTOValidator().Validate(new EventBasedReportQueryDTO { DateFrom = new DateTime(2024, 2, 1), DateTo = new DateTime(2024, 1, 1) }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ReportCategoryInvalid, Assert.Single(new OrganizationBasedReportQueryDTOValidator().Validate(new OrganizationBasedReportQueryDTO { CategoryId = -1 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.DonorTypeInvalid, Assert.Single(new OrganizationBasedReportQueryDTOValidator().Validate(new OrganizationBasedReportQueryDTO { DonorTypeId = 3 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ReportFamilyGroupRequired, Assert.Single(new FamilyReportQueryDTOValidator().Validate(new FamilyReportQueryDTO()).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ReportSortInvalid, Assert.Single(new FamilyReportQueryDTOValidator().Validate(new FamilyReportQueryDTO { GroupId = 3, SortBy = "event" }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ReportDonorRequired, Assert.Single(new IndividualReportQueryDTOValidator().Validate(new IndividualReportQueryDTO()).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ReportSortInvalid, Assert.Single(new IndividualReportQueryDTOValidator().Validate(new IndividualReportQueryDTO { DonorId = 7, SortBy = "member" }).Errors).ErrorMessage);
            Assert.False(new IndividualReportQueryDTOValidator().Validate(new IndividualReportQueryDTO { DonorId = 7, PageNumber = 0 }).IsValid);
        }

        /// <summary>
        /// The shared rules of ReportRuleExtensions: the donor type accepts 1 and 2 on both grouped reports; the date order applies to every
        /// donation report (an equal or open range passes); and the dated report lists outside the donation reports keep the same date rule.
        /// </summary>
        [Fact]
        public void SharedReportRules_AnswerTheirMessages()
        {
            Assert.True(new EventBasedReportQueryDTOValidator().Validate(new EventBasedReportQueryDTO { DonorTypeId = 1 }).IsValid);
            Assert.True(new OrganizationBasedReportQueryDTOValidator().Validate(new OrganizationBasedReportQueryDTO { DonorTypeId = 2 }).IsValid);
            Assert.Equal(DonorMessages.DonorTypeInvalid, Assert.Single(new OrganizationBasedReportQueryDTOValidator().Validate(new OrganizationBasedReportQueryDTO { DonorTypeId = 0 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ReportDateRangeInvalid, Assert.Single(new FamilyReportQueryDTOValidator().Validate(new FamilyReportQueryDTO { GroupId = 3, DateFrom = new DateTime(2024, 2, 1), DateTo = new DateTime(2024, 1, 1) }).Errors).ErrorMessage);
            Assert.True(new IndividualReportQueryDTOValidator().Validate(new IndividualReportQueryDTO { DonorId = 7, DateFrom = new DateTime(2024, 1, 1), DateTo = new DateTime(2024, 1, 1) }).IsValid);
            Assert.True(new IndividualReportQueryDTOValidator().Validate(new IndividualReportQueryDTO { DonorId = 7, DateTo = new DateTime(2024, 1, 1) }).IsValid);
            Assert.Equal(DonorMessages.ReportDateRangeInvalid, Assert.Single(new ReportQueryDTOValidator().Validate(new ReportQueryDTO { DateFrom = new DateTime(2024, 2, 1), DateTo = new DateTime(2024, 1, 1) }).Errors).ErrorMessage);
        }
    }
}
