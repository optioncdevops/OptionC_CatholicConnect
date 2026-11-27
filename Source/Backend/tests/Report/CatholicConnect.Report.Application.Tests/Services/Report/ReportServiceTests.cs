namespace CatholicConnect.Report.Application.Tests.Services.Report
{
    /// <summary>
    /// Tests for <see cref="ReportService"/>: every outcome of the Diocese List report with its exact status code and message (success, no user,
    /// a token of another portal, no right, too many rows, the exception path) and the filters passed to the repository.
    /// </summary>
    public class ReportServiceTests
    {
        private readonly FakeReportRepository _repository = new();

        private ReportService Service(UserContextData? user = null)
        {
            return new ReportService(_repository, user ?? new UserContextData { UserId = 7, RoleId = 1 }, NullLogger<ReportService>.Instance);
        }

        [Fact]
        public async Task GetDioceseListReportAsync_RowsWithinLimit_ReturnsSuccessWithTheRows()
        {
            _repository.AccessRight = 2;
            _repository.Data = new DioceseListReportDataResult { Rows = [new DioceseListReportResult { Code = "D1", Name = "Madras" }], TotalCount = 1 };
            var query = new DioceseListReportQueryDTO { Search = "Ma", IsClosed = false, SortBy = "code", SortDescending = true };

            var result = await Service().GetDioceseListReportAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Data.Rows, result.ResultData);
            Assert.Same(query, _repository.ReceivedQuery);
            Assert.Equal(AcutisFeature.Diocese, _repository.ReceivedFeatureId);
        }

        [Fact]
        public async Task GetDioceseListReportAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(new UserContextData()).GetDioceseListReportAsync(new DioceseListReportQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Theory]
        [InlineData(4, 0, 0)]
        [InlineData(0, 9, 0)]
        [InlineData(0, 0, 3)]
        public async Task GetDioceseListReportAsync_TokenOfAnotherPortal_ReturnsForbiddenWithoutReadingData(int dioceseId, int parishId, int organizationId)
        {
            var user = new UserContextData { UserId = 7, RoleId = 1, DioceseId = dioceseId, ParishId = parishId, OrganizationId = organizationId };

            var result = await Service(user).GetDioceseListReportAsync(new DioceseListReportQueryDTO());

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetDioceseListReportAsync_NoRightOnTheFeature_ReturnsForbiddenWithoutReadingRows()
        {
            _repository.AccessRight = 0;

            var result = await Service().GetDioceseListReportAsync(new DioceseListReportQueryDTO());

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Null(_repository.ReceivedQuery);
        }

        [Fact]
        public async Task GetDioceseListReportAsync_MoreRowsThanTheLimit_ReturnsUnprocessableEntityWithTheLimit()
        {
            _repository.Data = new DioceseListReportDataResult { TotalCount = ReportLimits.MaxRows + 1 };

            var result = await Service().GetDioceseListReportAsync(new DioceseListReportQueryDTO());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal("The Report Has More Than 5000 Rows. Narrow The Search Or The Status And Print Again.", result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetDioceseListReportAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetDioceseListReportAsync(new DioceseListReportQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        /// <summary>
        /// Hand-written fake of <see cref="IReportRepository"/>: answers <see cref="AccessRight"/> and <see cref="Data"/>, or throws, and records the calls.
        /// </summary>
        private sealed class FakeReportRepository: IReportRepository
        {
            /// <summary>Gets or sets the right the access check answers (Read/Write by default).</summary>
            public int AccessRight { get; set; } = 1;

            /// <summary>Gets the feature of the last access check.</summary>
            public int ReceivedFeatureId { get; private set; }

            /// <summary>Gets or sets the answer of the list procedure.</summary>
            public DioceseListReportDataResult Data { get; set; } = new();

            /// <summary>Gets or sets a value indicating whether the call throws.</summary>
            public bool Throws { get; set; }

            /// <summary>Gets the number of calls.</summary>
            public int Calls { get; private set; }

            /// <summary>Gets the filters of the last call.</summary>
            public DioceseListReportQueryDTO? ReceivedQuery { get; private set; }

            /// <summary>
            /// Records the call and answers <see cref="AccessRight"/>, or throws when <see cref="Throws"/> is set.
            /// </summary>
            /// <param name="featureId">The feature checked.</param>
            /// <returns>The configured right.</returns>
            /// <exception cref="InvalidOperationException">Thrown when <see cref="Throws"/> is set.</exception>
            public Task<int> GetAcutisAccessRightAsync(int featureId)
            {
                Calls++;
                ReceivedFeatureId = featureId;
                return Throws ? throw new InvalidOperationException("Database unavailable.") : Task.FromResult(AccessRight);
            }

            /// <summary>
            /// Records the call and answers <see cref="Data"/>, or throws when <see cref="Throws"/> is set.
            /// </summary>
            /// <param name="query">The filters of the report.</param>
            /// <returns>The configured answer.</returns>
            /// <exception cref="InvalidOperationException">Thrown when <see cref="Throws"/> is set.</exception>
            public Task<DioceseListReportDataResult> GetDioceseListReportAsync(DioceseListReportQueryDTO query)
            {
                Calls++;
                ReceivedQuery = query;
                return Throws ? throw new InvalidOperationException("Database unavailable.") : Task.FromResult(Data);
            }
        }
    }
}
