namespace CatholicConnect.Donor.Application.Tests.Services.GroupReport
{
    /// <summary>
    /// Tests of GroupReportService: the picker and the list (200, or 404 for another organisation's group), the Excel export (the Family Groups
    /// and Friends Groups rows, "-" for an empty purpose), the export cap (422) and a 500 for every exception.
    /// </summary>
    public class GroupReportServiceTests
    {
        private readonly FakeReportRepository _repository = new();

        /// <summary>Builds the service as an Admin of organisation 1030 with the real workbook builder.</summary>
        /// <returns>The service.</returns>
        private GroupReportService Service()
        {
            return new GroupReportService(_repository, new ExcelWorkbookService(), new UserContextData { UserId = 12, OrganizationId = 1030, RoleId = 2 }, NullLogger<GroupReportService>.Instance);
        }

        /// <summary>The reads answer 200 in scope and 404 out of scope.</summary>
        [Fact]
        public async Task Reads_ScopeDecidesTheStatus()
        {
            var groups = await Service().GetGroupsAsync();
            var list = await Service().GetListAsync(new GroupReportQueryDTO());
            _repository.InScope = false;
            var missing = await Service().GetListAsync(new GroupReportQueryDTO { GroupId = 99 });
            var missingExport = await Service().ExportAsync(new GroupReportQueryDTO { GroupId = 99 });

            Assert.Equal(ErrorCodes.Success, groups.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, groups.StatusMessage);
            Assert.Equal(2, Assert.IsType<List<GroupReportPickerResult>>(groups.ResultData).Count);
            Assert.Equal(ErrorCodes.Success, list.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, list.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missingExport.StatusMessage);
        }

        /// <summary>The export holds a sub-header row before each block and the group count.</summary>
        [Fact]
        public async Task Export_BuildsTheWorkbook()
        {
            var result = await Service().ExportAsync(new GroupReportQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);

            var sheet = new ExcelWorkbookService().ReadFirstSheet(new MemoryStream(file.Content), 20, 4);
            Assert.Equal(ReportLimits.GroupFileName, file.FileName);
            Assert.Contains(sheet.Rows, row => row[0] == "Family Groups");
            Assert.Contains(sheet.Rows, row => row[0] == "Friends Groups");
            Assert.Contains(sheet.Rows, row => row[0] == "Doe, Jane" && row[1] == "-" && row[2] == "2");
            Assert.Contains(sheet.Rows, row => row[0] == "Total Groups" && row[1] == "2");
        }

        /// <summary>More rows than the cap answer 422; an exception answers 500 for every method.</summary>
        [Fact]
        public async Task CapAndExceptions_MapToTheirStatus()
        {
            _repository.TotalCount = ReportLimits.ExportMaxRows + 1;
            Assert.Equal(ErrorCodes.UnprocessableEntity, (await Service().ExportAsync(new GroupReportQueryDTO())).StatusCode);

            _repository.Throws = true;
            ResultArgs[] results = [await Service().GetGroupsAsync(), await Service().GetListAsync(new GroupReportQueryDTO()), await Service().ExportAsync(new GroupReportQueryDTO())];
            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
                Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            });
        }
    }
}
