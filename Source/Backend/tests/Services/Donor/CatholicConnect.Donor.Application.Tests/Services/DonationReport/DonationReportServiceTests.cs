namespace CatholicConnect.Donor.Application.Tests.Services.DonationReport
{
    /// <summary>
    /// Tests of DonationReportService: the reads (200, or 404 for another organisation's event, category, family group or donor), the Excel
    /// exports (cash and gift columns, the group column in Group mode, the Organization mark, Grand Total and Estimated Grand Total), the export
    /// cap (422) and a 500 for every exception.
    /// </summary>
    public class DonationReportServiceTests
    {
        private readonly FakeReportRepository _repository = new();

        /// <summary>Builds the service as an Admin of organisation 1030 with the real workbook builder.</summary>
        /// <returns>The service.</returns>
        private DonationReportService Service()
        {
            return new DonationReportService(_repository, new ExcelWorkbookService(), new UserContextData { UserId = 12, OrganizationId = 1030, RoleId = 2 }, NullLogger<DonationReportService>.Instance);
        }

        /// <summary>The reads answer 200 in scope and 404 "No record found." out of scope.</summary>
        [Fact]
        public async Task Reads_ScopeDecidesTheStatus()
        {
            ResultArgs[] found = [await Service().GetEventBasedAsync(new EventBasedReportQueryDTO()), await Service().GetOrganizationBasedAsync(new OrganizationBasedReportQueryDTO()), await Service().GetFamilyAsync(new FamilyReportQueryDTO { GroupId = 3 }), await Service().GetIndividualAsync(new IndividualReportQueryDTO { DonorId = 7 })];
            _repository.InScope = false;
            ResultArgs[] missing = [await Service().GetEventBasedAsync(new EventBasedReportQueryDTO { EventId = 99 }), await Service().GetOrganizationBasedAsync(new OrganizationBasedReportQueryDTO { CategoryId = 99 }), await Service().GetFamilyAsync(new FamilyReportQueryDTO { GroupId = 99 }), await Service().GetIndividualAsync(new IndividualReportQueryDTO { DonorId = 99 }), await Service().ExportFamilyAsync(new FamilyReportQueryDTO { GroupId = 99 })];

            Assert.All(found, result =>
            {
                Assert.Equal(ErrorCodes.Success, result.StatusCode);
                Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            });
            Assert.Equal(25m, Assert.IsType<DonationPagedResult<EventBasedReportRowResult>>(found[0].ResultData).Items[0].EventTotal);
            Assert.All(missing, result =>
            {
                Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
                Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            });
        }

        /// <summary>The Event Based export: gift columns and the group column in Group mode, Estimated Grand Total.</summary>
        [Fact]
        public async Task ExportEventBased_Gifts_BuildsTheWorkbook()
        {
            var result = await Service().ExportEventBasedAsync(new EventBasedReportQueryDTO { Kind = ReportLimits.KindGift, DonorTypeId = DonationLimits.DonorTypeGroup, EventStatusId = 3 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(ReportLimits.EventBasedFileName, file.FileName);
            var sheet = new ExcelWorkbookService().ReadFirstSheet(new MemoryStream(file.Content), 20, 10);
            Assert.Contains(sheet.Rows, row => row[0] == "Event Status" && row[1] == "Completed");
            Assert.Contains(sheet.Rows, row => row[0] == "Event Name" && row[1] == "Group Name" && row[5] == "Is Inkind");
            Assert.Contains(sheet.Rows, row => row[0] == "Feast" && row[1] == "Unit 1A" && row[5] == "Yes" && row[6] == "Rice" && row[8] == "3");
            Assert.Contains(sheet.Rows, row => row[0] == "Estimated Grand Total" && row[9] == "25.00");
        }

        /// <summary>The cash exports: Donated As, the Organization mark of Family and Individual rows, Grand Total.</summary>
        [Fact]
        public async Task ExportCash_BuildsTheWorkbooks()
        {
            ResultArgs[] exports = [await Service().ExportOrganizationBasedAsync(new OrganizationBasedReportQueryDTO()), await Service().ExportFamilyAsync(new FamilyReportQueryDTO { GroupId = 3 }), await Service().ExportIndividualAsync(new IndividualReportQueryDTO { DonorId = 7 })];
            Assert.All(exports, result =>
            {
                Assert.Equal(ErrorCodes.Success, result.StatusCode);
                Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            });
            var organization = Assert.IsType<FileDownloadResult>(exports[0].ResultData);
            var family = Assert.IsType<FileDownloadResult>(exports[1].ResultData);
            var individual = Assert.IsType<FileDownloadResult>(exports[2].ResultData);

            var organizationSheet = new ExcelWorkbookService().ReadFirstSheet(new MemoryStream(organization.Content), 20, 7);
            var familySheet = new ExcelWorkbookService().ReadFirstSheet(new MemoryStream(family.Content), 20, 8);
            var individualSheet = new ExcelWorkbookService().ReadFirstSheet(new MemoryStream(individual.Content), 20, 8);
            Assert.Equal(ReportLimits.OrganizationBasedFileName, organization.FileName);
            Assert.Contains(organizationSheet.Rows, row => row[0] == "Normal" && row[4] == "By CC");
            Assert.Contains(familySheet.Rows, row => row[0] == "Family Group" && row[1] == "Unit 1A");
            Assert.Contains(familySheet.Rows, row => row[1] == "Mother" && row[4] == "Normal (Organization)" && row[5] == "By Check");
            Assert.Contains(familySheet.Rows, row => row[0] == "Grand Total" && row[7] == "40.00");
            Assert.Contains(individualSheet.Rows, row => row[3] == "Feast" && row[4] == "Test Gp" && row[5] == "By eCheck");
            Assert.Equal([true, true, true], _repository.Exports);
        }

        /// <summary>More rows than the cap answer 422; an exception answers 500 for every method.</summary>
        [Fact]
        public async Task CapAndExceptions_MapToTheirStatus()
        {
            _repository.TotalCount = ReportLimits.ExportMaxRows + 1;
            ResultArgs[] capped = [await Service().ExportEventBasedAsync(new EventBasedReportQueryDTO()), await Service().ExportOrganizationBasedAsync(new OrganizationBasedReportQueryDTO()), await Service().ExportFamilyAsync(new FamilyReportQueryDTO { GroupId = 3 }), await Service().ExportIndividualAsync(new IndividualReportQueryDTO { DonorId = 7 })];
            Assert.All(capped, result => Assert.Equal(DonorMessages.ReportTooManyRows, result.StatusMessage));
            Assert.All(capped, result => Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode));

            _repository.Throws = true;
            ResultArgs[] results = [await Service().GetEventBasedAsync(new EventBasedReportQueryDTO()), await Service().ExportEventBasedAsync(new EventBasedReportQueryDTO()), await Service().GetOrganizationBasedAsync(new OrganizationBasedReportQueryDTO()), await Service().ExportOrganizationBasedAsync(new OrganizationBasedReportQueryDTO()), await Service().GetFamilyAsync(new FamilyReportQueryDTO()), await Service().ExportFamilyAsync(new FamilyReportQueryDTO()), await Service().GetIndividualAsync(new IndividualReportQueryDTO()), await Service().ExportIndividualAsync(new IndividualReportQueryDTO())];
            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
                Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            });
        }
    }
}
