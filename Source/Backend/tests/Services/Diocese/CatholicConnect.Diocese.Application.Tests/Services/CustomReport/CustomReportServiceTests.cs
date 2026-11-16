namespace CatholicConnect.Diocese.Application.Tests.Services.CustomReport
{
    /// <summary>
    /// Tests for <see cref="CustomReportService"/>: every outcome of the custom report pages with its status code and message, including the name rule (409), the column rules (422), another
    /// diocese's report (404) and the run: a column that is not in the catalogue is refused before anything is read, a saved report drops deactivated columns, and the cells become one
    /// array of values per person aligned with the headers.
    /// </summary>
    public class CustomReportServiceTests
    {
        private readonly FakeCustomReportRepository _repository = new();

        private CustomReportService Service(UserContextData? user = null)
        {
            return new CustomReportService(_repository, user ?? TestUsers.SignedIn(), NullLogger<CustomReportService>.Instance);
        }

        [Fact]
        public async Task GetCustomReportListAsync_Success_ReturnsThePage()
        {
            var result = await Service().GetCustomReportListAsync(new CustomReportQueryDTO { PageNumber = 2, PageSize = 20 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var page = Assert.IsType<PagedResult<CustomReportSummaryResult>>(result.ResultData);
            Assert.Equal(2, page.PageNumber);
            Assert.Equal(20, page.PageSize);
        }

        [Fact]
        public async Task GetCustomReportByIdAsync_Found_ReturnsTheReport()
        {
            _repository.Report = new CustomReportResult { Id = 3, TypeId = 4, Name = "Pastors", ColumnIds = [402, 417] };

            var result = await Service().GetCustomReportByIdAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal([402, 417], Assert.IsType<CustomReportResult>(result.ResultData).ColumnIds);
        }

        [Fact]
        public async Task GetCustomReportByIdAsync_NotInTheDiocese_ReturnsNotFound()
        {
            var result = await Service().GetCustomReportByIdAsync(99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetCustomReportColumnsAsync_GroupsTheCatalogueByCategoryInOrder()
        {
            var result = await Service().GetCustomReportColumnsAsync(new CustomReportColumnsQueryDTO { TypeId = 4 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var groups = Assert.IsType<List<CustomReportColumnGroupResult>>(result.ResultData);
            Assert.Equal(["Personal Details", "Contact Information"], groups.Select(group => group.Category));
            Assert.Equal([401, 402], groups[0].Columns.Select(column => column.Id));
            Assert.Equal([417], groups[1].Columns.Select(column => column.Id));
            Assert.Equal(4, _repository.CatalogueTypeId);
        }

        [Fact]
        public async Task RunCustomReportAsync_Preview_ReturnsHeadersAndRowsAlignedWithTheColumns()
        {
            _repository.Page = new CustomReportPageResult
            {
                TotalCount = 37,
                Cells =
                [
                    new CustomReportCellResult { RowNo = 2, ColumnId = 402, Value = "Bob" },
                    new CustomReportCellResult { RowNo = 2, ColumnId = 417, Value = null },
                    new CustomReportCellResult { RowNo = 1, ColumnId = 402, Value = "Anna" },
                    new CustomReportCellResult { RowNo = 1, ColumnId = 417, Value = "555" }
                ]
            };

            var result = await Service().RunCustomReportAsync(new CustomReportRunQueryDTO { TypeId = 4, ColumnIds = [402, 417], PageNumber = 3, PageSize = 2 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var run = Assert.IsType<CustomReportRunResult>(result.ResultData);
            Assert.Equal([402, 417], run.Columns.Select(column => column.Id));
            Assert.Equal(["First Name", "Mobile Number"], run.Columns.Select(column => column.Label));
            Assert.Equal(2, run.Rows.Count);
            Assert.Equal(["Anna", "555"], run.Rows[0]);
            Assert.Equal(["Bob", null], run.Rows[1]);
            Assert.Equal(37, run.TotalCount);
            Assert.Equal(3, run.PageNumber);
            Assert.Equal(2, run.PageSize);
            Assert.Equal(4, _repository.RunTypeId);
            Assert.Equal([402, 417], _repository.RunColumnIds);
        }

        [Fact]
        public async Task RunCustomReportAsync_Preview_KeepsTheDisplayOrderOfTheColumnsSent()
        {
            var result = await Service().RunCustomReportAsync(new CustomReportRunQueryDTO { TypeId = 4, ColumnIds = [417, 401, 402] });

            var run = Assert.IsType<CustomReportRunResult>(result.ResultData);
            Assert.Equal([417, 401, 402], run.Columns.Select(column => column.Id));
            Assert.Equal([417, 401, 402], _repository.RunColumnIds);
        }

        [Fact]
        public async Task RunCustomReportAsync_PreviewWithAColumnOutsideTheCatalogue_IsRefusedBeforeAnythingIsRead()
        {
            var result = await Service().RunCustomReportAsync(new CustomReportRunQueryDTO { TypeId = 4, ColumnIds = [402, 502] });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DioceseMessages.CustomReportColumnInvalid, result.StatusMessage);
            Assert.DoesNotContain(nameof(ICustomReportRepository.RunCustomReportAsync), _repository.Calls);
        }

        [Fact]
        public async Task RunCustomReportAsync_PreviewWithAnInactiveColumn_IsRefused()
        {
            _repository.Catalogue = [new CustomReportColumnResult { Id = 402, Category = "Personal Details", Label = "First Name" }];

            var result = await Service().RunCustomReportAsync(new CustomReportRunQueryDTO { TypeId = 4, ColumnIds = [402, 417] });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.DoesNotContain(nameof(ICustomReportRepository.RunCustomReportAsync), _repository.Calls);
        }

        [Fact]
        public async Task RunCustomReportAsync_PreviewWithNoColumns_IsRefused()
        {
            var result = await Service().RunCustomReportAsync(new CustomReportRunQueryDTO { TypeId = 4, ColumnIds = [] });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.DoesNotContain(nameof(ICustomReportRepository.RunCustomReportAsync), _repository.Calls);
        }

        [Fact]
        public async Task RunCustomReportAsync_SavedReport_UsesItsTypeAndColumns()
        {
            _repository.Report = new CustomReportResult { Id = 3, TypeId = 4, ColumnIds = [417, 402] };

            var result = await Service().RunCustomReportAsync(new CustomReportRunQueryDTO { ReportId = 3 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(4, _repository.RunTypeId);
            Assert.Equal([417, 402], _repository.RunColumnIds);
            Assert.Equal([417, 402], Assert.IsType<CustomReportRunResult>(result.ResultData).Columns.Select(column => column.Id));
        }

        [Fact]
        public async Task RunCustomReportAsync_SavedReportWithADeactivatedColumn_DropsItAndRuns()
        {
            _repository.Report = new CustomReportResult { Id = 3, TypeId = 4, ColumnIds = [402, 999] };

            var result = await Service().RunCustomReportAsync(new CustomReportRunQueryDTO { ReportId = 3 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([402], _repository.RunColumnIds);
        }

        [Fact]
        public async Task RunCustomReportAsync_SavedReportWithNoActiveColumnLeft_ReturnsUnprocessableEntity()
        {
            _repository.Report = new CustomReportResult { Id = 3, TypeId = 4, ColumnIds = [998, 999] };

            var result = await Service().RunCustomReportAsync(new CustomReportRunQueryDTO { ReportId = 3 });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.DoesNotContain(nameof(ICustomReportRepository.RunCustomReportAsync), _repository.Calls);
        }

        [Fact]
        public async Task RunCustomReportAsync_SavedReportOfAnotherDiocese_ReturnsNotFoundWithoutRunning()
        {
            var result = await Service().RunCustomReportAsync(new CustomReportRunQueryDTO { ReportId = 99 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Equal([nameof(ICustomReportRepository.GetCustomReportByIdAsync)], _repository.Calls);
        }

        [Fact]
        public async Task AddCustomReportAsync_Saved_ReturnsCreatedWithTheNewId()
        {
            _repository.AddResult = 15;

            var result = await Service().AddCustomReportAsync(new CustomReportDTO { TypeId = 4, Name = "A", ColumnIds = [402] });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(15, result.ResultData);
        }

        [Theory]
        [InlineData(CustomReportSaveStatus.NameExists, ErrorCodes.Conflict, DioceseMessages.CustomReportNameExists)]
        [InlineData(CustomReportSaveStatus.ColumnsInvalid, ErrorCodes.UnprocessableEntity, DioceseMessages.CustomReportColumnInvalid)]
        [InlineData(CustomReportSaveStatus.TypeInvalid, ErrorCodes.UnprocessableEntity, DioceseMessages.CustomReportTypeInvalid)]
        public async Task AddCustomReportAsync_RefusedByTheProcedure_ReturnsTheMatchingStatus(CustomReportSaveStatus status, int code, string message)
        {
            _repository.AddResult = (int)status;

            var result = await Service().AddCustomReportAsync(new CustomReportDTO { TypeId = 4, Name = "A", ColumnIds = [402] });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddCustomReportAsync_UnexpectedCode_ReturnsInternalServerError()
        {
            _repository.AddResult = 0;

            var result = await Service().AddCustomReportAsync(new CustomReportDTO { TypeId = 4, Name = "A", ColumnIds = [402] });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Theory]
        [InlineData(CustomReportSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(CustomReportSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(CustomReportSaveStatus.NameExists, ErrorCodes.Conflict, DioceseMessages.CustomReportNameExists)]
        [InlineData(CustomReportSaveStatus.ColumnsInvalid, ErrorCodes.UnprocessableEntity, DioceseMessages.CustomReportColumnInvalid)]
        [InlineData(CustomReportSaveStatus.TypeInvalid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateCustomReportAsync_EveryOutcome_ReturnsItsStatusAndMessage(CustomReportSaveStatus status, int code, string message)
        {
            _repository.Status = status;

            var result = await Service().UpdateCustomReportAsync(new CustomReportUpdateDTO { Id = 3, Name = "A", ColumnIds = [402] });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(CustomReportSaveStatus.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(CustomReportSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(CustomReportSaveStatus.NameExists, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteCustomReportAsync_EveryOutcome_ReturnsItsStatusAndMessage(CustomReportSaveStatus status, int code, string message)
        {
            _repository.Status = status;

            var result = await Service().DeleteCustomReportAsync(3);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task EveryAction_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var service = Service(TestUsers.Anonymous());

            var results = new[]
            {
                await service.GetCustomReportListAsync(new CustomReportQueryDTO()),
                await service.GetCustomReportByIdAsync(1),
                await service.GetCustomReportColumnsAsync(new CustomReportColumnsQueryDTO { TypeId = 4 }),
                await service.RunCustomReportAsync(new CustomReportRunQueryDTO { ReportId = 1 }),
                await service.AddCustomReportAsync(new CustomReportDTO()),
                await service.UpdateCustomReportAsync(new CustomReportUpdateDTO()),
                await service.DeleteCustomReportAsync(1)
            };

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
                Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            });
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task EveryAction_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;
            var service = Service();

            var results = new[]
            {
                await service.GetCustomReportListAsync(new CustomReportQueryDTO()),
                await service.GetCustomReportByIdAsync(1),
                await service.GetCustomReportColumnsAsync(new CustomReportColumnsQueryDTO { TypeId = 4 }),
                await service.RunCustomReportAsync(new CustomReportRunQueryDTO { TypeId = 4, ColumnIds = [402] }),
                await service.AddCustomReportAsync(new CustomReportDTO()),
                await service.UpdateCustomReportAsync(new CustomReportUpdateDTO()),
                await service.DeleteCustomReportAsync(1)
            };

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
                Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            });
        }
    }
}
