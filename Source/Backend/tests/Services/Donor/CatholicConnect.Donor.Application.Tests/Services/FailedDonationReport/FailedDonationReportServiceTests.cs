namespace CatholicConnect.Donor.Application.Tests.Services.FailedDonationReport
{
    /// <summary>
    /// Tests of FailedDonationReportService: the read (200), the Excel export of each tab (sheet name, columns, Grand Total), the export cap
    /// (422) and a 500 for every exception.
    /// </summary>
    public class FailedDonationReportServiceTests
    {
        private readonly FakeReportRepository _repository = new();

        /// <summary>Builds the service as an Admin of organisation 1030 with the real workbook builder.</summary>
        /// <returns>The service.</returns>
        private FailedDonationReportService Service()
        {
            return new FailedDonationReportService(_repository, new ExcelWorkbookService(), new UserContextData { UserId = 12, OrganizationId = 1030, RoleId = 2 }, NullLogger<FailedDonationReportService>.Instance);
        }

        /// <summary>The read answers 200 with the page.</summary>
        [Fact]
        public async Task GetListAsync_AnswersThePage()
        {
            var result = await Service().GetListAsync(new FailedDonationReportQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal("Rejected", Assert.IsType<DonationPagedResult<FailedDonationReportRowResult>>(result.ResultData).Items[0].PaymentStatusName);
        }

        /// <summary>Each tab exports its own sheet and columns.</summary>
        [Fact]
        public async Task Export_EachTab_BuildsItsSheet()
        {
            ResultArgs[] exports = [await Service().ExportAsync(new FailedDonationReportQueryDTO()), await Service().ExportAsync(new FailedDonationReportQueryDTO { ListKind = ReportLimits.ListCheque })];
            Assert.All(exports, result =>
            {
                Assert.Equal(ErrorCodes.Success, result.StatusCode);
                Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            });
            var online = Assert.IsType<FileDownloadResult>(exports[0].ResultData);
            var cheques = Assert.IsType<FileDownloadResult>(exports[1].ResultData);

            var onlineSheet = new ExcelWorkbookService().ReadFirstSheet(new MemoryStream(online.Content), 10, 10);
            var chequeSheet = new ExcelWorkbookService().ReadFirstSheet(new MemoryStream(cheques.Content), 10, 9);
            Assert.Equal(ReportLimits.FailedFileName, online.FileName);
            Assert.Equal("Online Donations", onlineSheet.Name);
            Assert.Contains(onlineSheet.Rows, row => row[6] == "Credit Card" && row[7] == "Rejected" && row[8] == "Card Declined");
            Assert.Contains(onlineSheet.Rows, row => row[0] == "Grand Total" && row[9] == "9.00");
            Assert.Equal("Check Donations", chequeSheet.Name);
            Assert.Contains(chequeSheet.Rows, row => row[6] == "1001" && row[7] == "Signature Missing" && row[8] == "75.00");
        }

        /// <summary>More rows than the cap answer 422; an exception answers 500.</summary>
        [Fact]
        public async Task CapAndExceptions_MapToTheirStatus()
        {
            _repository.TotalCount = ReportLimits.ExportMaxRows + 1;
            var capped = await Service().ExportAsync(new FailedDonationReportQueryDTO());
            Assert.Equal(ErrorCodes.UnprocessableEntity, capped.StatusCode);
            Assert.Equal(DonorMessages.ReportTooManyRows, capped.StatusMessage);

            _repository.Throws = true;
            ResultArgs[] results = [await Service().GetListAsync(new FailedDonationReportQueryDTO()), await Service().ExportAsync(new FailedDonationReportQueryDTO())];
            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
                Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            });
        }
    }
}
