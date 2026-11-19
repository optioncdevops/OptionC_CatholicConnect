namespace CatholicConnect.Donor.Application.Tests.Services.DonorReport
{
    /// <summary>
    /// Tests of DonorReportService: the reads (200), the Excel exports (a real workbook with the title, the filters, the columns of the screen,
    /// the " * " mark, the total row, a formula-like text kept as text), the export cap (422) and a 500 for every exception.
    /// </summary>
    public class DonorReportServiceTests
    {
        private readonly FakeReportRepository _repository = new();

        /// <summary>Builds the service as an Admin of organisation 1030 with the real workbook builder.</summary>
        /// <returns>The service.</returns>
        private DonorReportService Service()
        {
            return new DonorReportService(_repository, new ExcelWorkbookService(), new UserContextData { UserId = 12, OrganizationId = 1030, RoleId = 2 }, NullLogger<DonorReportService>.Instance);
        }

        /// <summary>The reads answer 200 with the repository's data, and read a page (not an export).</summary>
        [Fact]
        public async Task Reads_AnswerTheData()
        {
            var filters = await Service().GetFiltersAsync();
            var list = await Service().GetListAsync(new DonorReportQueryDTO());
            var top = await Service().GetTopDonorsAsync(new TopDonorQueryDTO());

            Assert.Equal(ErrorCodes.Success, filters.StatusCode);
            Assert.Equal(12, Assert.IsType<DonorReportFilterResult>(filters.ResultData).EventsCount);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, list.StatusMessage);
            Assert.Equal(150.5m, Assert.IsType<DonationPagedResult<DonorReportRowResult>>(list.ResultData).TotalAmount);
            Assert.Equal(20m, Assert.IsType<TopDonorPagedResult>(top.ResultData).TotalFunds);
            Assert.Equal([false, false], _repository.Exports);
        }

        /// <summary>The Donor List export is an .xlsx with the title, the filters, the header, the rows (the OptionC mark) and the Total.</summary>
        [Fact]
        public async Task Export_BuildsTheWorkbook()
        {
            _repository.Name = "=HYPERLINK(\"x\")";
            var result = await Service().ExportAsync(new DonorReportQueryDTO { StateId = 33, DonorStatus = ReportLimits.DonorStatusActive, DateFrom = new DateTime(2024, 1, 1) });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(ReportLimits.DonorListFileName, file.FileName);
            Assert.Equal(ReportLimits.ExportContentType, file.ContentType);
            var sheet = new ExcelWorkbookService().ReadFirstSheet(new MemoryStream(file.Content), 20, 13);
            Assert.Equal("Donor List", sheet.Rows[0][0]);
            Assert.Contains(sheet.Rows, row => row[0] == "Donor State" && row[1] == "Ohio");
            Assert.Contains(sheet.Rows, row => row[0] == "Start Date" && row[1] == "01/01/2024");
            Assert.Contains(sheet.Rows, row => row[0] == "Donor Name" && row[12] == "Funds Donated");
            Assert.Contains(sheet.Rows, row => row[0] == "=HYPERLINK(\"x\")");
            Assert.Contains(sheet.Rows, row => row[0] == "Roe, Ann * " && row[11] == "2 Year");
            Assert.Contains(sheet.Rows, row => row[0] == "Total" && row[12] == "150.50");
            Assert.Equal([true], _repository.Exports);
        }

        /// <summary>The Top Donor export holds the rows and both totals.</summary>
        [Fact]
        public async Task ExportTopDonors_BuildsTheWorkbook()
        {
            var result = await Service().ExportTopDonorsAsync(new TopDonorQueryDTO { Search = "Doe" });

            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(ReportLimits.TopDonorFileName, file.FileName);
            var sheet = new ExcelWorkbookService().ReadFirstSheet(new MemoryStream(file.Content), 10, 5);
            Assert.Contains(sheet.Rows, row => row[0] == "Search" && row[1] == "Doe");
            Assert.Contains(sheet.Rows, row => row[0] == "Total" && row[3] == "10.00" && row[4] == "20.00");
        }

        /// <summary>More rows than the cap answer 422 with the catalog text; an exception answers 500 for every method.</summary>
        [Fact]
        public async Task CapAndExceptions_MapToTheirStatus()
        {
            _repository.TotalCount = ReportLimits.ExportMaxRows + 1;
            ResultArgs[] capped = [await Service().ExportAsync(new DonorReportQueryDTO()), await Service().ExportTopDonorsAsync(new TopDonorQueryDTO())];
            Assert.All(capped, result =>
            {
                Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
                Assert.Equal(DonorMessages.ReportTooManyRows, result.StatusMessage);
            });

            _repository.Throws = true;
            ResultArgs[] results = [await Service().GetFiltersAsync(), await Service().GetListAsync(new DonorReportQueryDTO()), await Service().ExportAsync(new DonorReportQueryDTO()), await Service().GetTopDonorsAsync(new TopDonorQueryDTO()), await Service().ExportTopDonorsAsync(new TopDonorQueryDTO())];
            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
                Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            });
        }
    }
}
