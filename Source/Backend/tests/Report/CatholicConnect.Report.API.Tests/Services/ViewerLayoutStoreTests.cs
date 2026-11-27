namespace CatholicConnect.Report.API.Tests.Services
{
    /// <summary>
    /// Tests for <see cref="ViewerLayoutStore"/>: the known and unknown report names, the layout of the Diocese List, the filters read from the report
    /// URL, the data set on the report, and the refusals (an invalid filter, a refusal of the service) shown with the API's message.
    /// </summary>
    public class ViewerLayoutStoreTests
    {
        private readonly FakeReportService _service = new();

        private ViewerLayoutStore Storage()
        {
            return new ViewerLayoutStore(_service, new DioceseListReportQueryDTOValidator(), new BaptismCertificateReportQueryDTOValidator());
        }

        [Fact]
        public void GetData_BaptismCertificate_ReturnsTheLayout()
        {
            byte[] layout = Storage().GetData("BaptismCertificate?id=7");

            Assert.NotEmpty(layout);
        }

        [Fact]
        public async Task AfterGetDataAsync_BaptismCertificateWithId_PassesTheIdAndSetsTheRow()
        {
            using var report = new XtraReport();

            await Storage().AfterGetDataAsync("BaptismCertificate?id=7", report);

            Assert.Same(_service.Certificates, report.DataSource);
            Assert.NotNull(_service.ReceivedCertificateQuery);
            Assert.Equal(7, _service.ReceivedCertificateQuery.Id);
        }

        [Theory]
        [InlineData("BaptismCertificate")]
        [InlineData("BaptismCertificate?id=")]
        [InlineData("BaptismCertificate?id=abc")]
        [InlineData("BaptismCertificate?id=0")]
        [InlineData("BaptismCertificate?id=-3")]
        public async Task AfterGetDataAsync_BaptismCertificateWithoutAValidId_ThrowsBaptismEntryInvalidWithoutCallingTheService(string url)
        {
            using var report = new XtraReport();

            var error = await Assert.ThrowsAsync<FaultException>(() => Storage().AfterGetDataAsync(url, report));

            Assert.Equal(ReportMessages.BaptismEntryInvalid, error.Message);
            Assert.Null(_service.ReceivedCertificateQuery);
        }

        [Fact]
        public async Task AfterGetDataAsync_BaptismCertificateRefused_ThrowsTheServiceMessage()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };
            using var report = new XtraReport();

            var error = await Assert.ThrowsAsync<FaultException>(() => Storage().AfterGetDataAsync("BaptismCertificate?id=99", report));

            Assert.Equal(ErrorMessages.NoRecordFound, error.Message);
            Assert.Null(report.DataSource);
        }

        [Fact]
        public void CanSetData_AnyUrl_ReturnsFalse()
        {
            Assert.False(Storage().CanSetData(PrintCatalog.DioceseList));
        }

        [Theory]
        [InlineData("DioceseList", true)]
        [InlineData("DioceseList?search=Ma", true)]
        [InlineData("Users", true)]
        [InlineData("Users?isClosed=false", true)]
        [InlineData("BaptismCertificate?id=7", true)]
        [InlineData("Unknown", false)]
        public void IsValidUrl_ReportName_ReturnsWhetherTheReportIsKnown(string url, bool expected)
        {
            Assert.Equal(expected, Storage().IsValidUrl(url));
        }

        [Theory]
        [InlineData(PrintCatalog.DioceseList)]
        [InlineData(PrintCatalog.Users)]
        public void GetData_KnownReport_ReturnsTheLayout(string name)
        {
            byte[] layout = Storage().GetData(name);

            Assert.NotEmpty(layout);
        }

        [Fact]
        public async Task AfterGetDataAsync_UsersWithFilters_PassesTheFiltersAndSetsTheDioceseRows()
        {
            using var report = new XtraReport();

            await Storage().AfterGetDataAsync("Users?search=Ma&isClosed=false", report);

            Assert.Same(_service.Rows, report.DataSource);
            Assert.NotNull(_service.ReceivedQuery);
            Assert.Equal("Ma", _service.ReceivedQuery.Search);
            Assert.False(_service.ReceivedQuery.IsClosed);
        }

        [Fact]
        public void GetData_UnknownReport_ThrowsReportNotFound()
        {
            var error = Assert.Throws<FaultException>(() => Storage().GetData("Unknown"));

            Assert.Equal(ReportMessages.ReportNotFound, error.Message);
        }

        [Fact]
        public async Task AfterGetDataAsync_DioceseListWithFilters_PassesTheFiltersAndSetsTheRows()
        {
            using var report = new XtraReport();

            await Storage().AfterGetDataAsync("DioceseList?search=%20Ma%20&isClosed=true&sortBy=code&sortDescending=true", report);

            Assert.Same(_service.Rows, report.DataSource);
            Assert.NotNull(_service.ReceivedQuery);
            Assert.Equal("Ma", _service.ReceivedQuery.Search);
            Assert.True(_service.ReceivedQuery.IsClosed);
            Assert.Equal("code", _service.ReceivedQuery.SortBy);
            Assert.True(_service.ReceivedQuery.SortDescending);
        }

        [Fact]
        public async Task AfterGetDataAsync_DioceseListWithoutFilters_PassesEmptyFilters()
        {
            using var report = new XtraReport();

            await Storage().AfterGetDataAsync(PrintCatalog.DioceseList, report);

            Assert.NotNull(_service.ReceivedQuery);
            Assert.Null(_service.ReceivedQuery.Search);
            Assert.Null(_service.ReceivedQuery.IsClosed);
            Assert.Null(_service.ReceivedQuery.SortBy);
            Assert.False(_service.ReceivedQuery.SortDescending);
        }

        [Fact]
        public async Task AfterGetDataAsync_StatusNotABoolean_ThrowsIsClosedInvalidWithoutCallingTheService()
        {
            using var report = new XtraReport();

            var error = await Assert.ThrowsAsync<FaultException>(() => Storage().AfterGetDataAsync("DioceseList?isClosed=maybe", report));

            Assert.Equal(ReportMessages.IsClosedInvalid, error.Message);
            Assert.Null(_service.ReceivedQuery);
        }

        [Fact]
        public async Task AfterGetDataAsync_InvalidSort_ThrowsTheValidatorMessageWithoutCallingTheService()
        {
            using var report = new XtraReport();

            var error = await Assert.ThrowsAsync<FaultException>(() => Storage().AfterGetDataAsync("DioceseList?sortBy=1x", report));

            Assert.Equal(ValidationMessages.SortByInvalid, error.Message);
            Assert.Null(_service.ReceivedQuery);
        }

        [Fact]
        public async Task AfterGetDataAsync_ServiceRefuses_ThrowsTheServiceMessage()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };
            using var report = new XtraReport();

            var error = await Assert.ThrowsAsync<FaultException>(() => Storage().AfterGetDataAsync(PrintCatalog.DioceseList, report));

            Assert.Equal(ErrorMessages.Forbidden, error.Message);
            Assert.Null(report.DataSource);
        }

        [Fact]
        public async Task AfterGetDataAsync_UnknownReport_ThrowsReportNotFound()
        {
            using var report = new XtraReport();

            var error = await Assert.ThrowsAsync<FaultException>(() => Storage().AfterGetDataAsync("Unknown", report));

            Assert.Equal(ReportMessages.ReportNotFound, error.Message);
        }

        /// <summary>
        /// Hand-written fake of <see cref="IReportService"/>: records the filters and answers success with <see cref="Rows"/> unless
        /// <see cref="Answer"/> is set.
        /// </summary>
        private sealed class FakeReportService: IReportService
        {
            /// <summary>Gets the rows a successful answer carries.</summary>
            public List<DioceseListReportResult> Rows { get; } = [new DioceseListReportResult { Code = "D1", Name = "Madras" }];

            /// <summary>Gets or sets an answer that replaces the successful one.</summary>
            public ResultArgs? Answer { get; set; }

            /// <summary>Gets the filters of the last call.</summary>
            public DioceseListReportQueryDTO? ReceivedQuery { get; private set; }

            /// <summary>
            /// Records the filters and answers <see cref="Answer"/>, or success with <see cref="Rows"/>.
            /// </summary>
            /// <param name="query">The filters of the report.</param>
            /// <returns>The configured answer.</returns>
            public Task<ResultArgs> GetDioceseListReportAsync(DioceseListReportQueryDTO query)
            {
                ReceivedQuery = query;
                return Task.FromResult(Answer ?? new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = Rows });
            }

            /// <summary>Gets the row a successful certificate answer carries.</summary>
            public List<BaptismCertificateReportResult> Certificates { get; } = [new BaptismCertificateReportResult { Id = 7, FirstName = "Nelson", LastName = "A" }];

            /// <summary>Gets the entry of the last certificate call, or null when it was not called.</summary>
            public BaptismCertificateReportQueryDTO? ReceivedCertificateQuery { get; private set; }

            /// <summary>
            /// Records the entry and answers <see cref="Answer"/>, or success with <see cref="Certificates"/>.
            /// </summary>
            /// <param name="query">The entry of the certificate.</param>
            /// <returns>The configured answer.</returns>
            public Task<ResultArgs> GetBaptismCertificateReportAsync(BaptismCertificateReportQueryDTO query)
            {
                ReceivedCertificateQuery = query;
                return Task.FromResult(Answer ?? new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = Certificates });
            }

            /// <summary>
            /// Not used by the report storage.
            /// </summary>
            /// <param name="input">The credentials typed.</param>
            /// <returns>Never returns.</returns>
            /// <exception cref="NotSupportedException">Always.</exception>
            public Task<ResultArgs> SignInPortalAsync(ReportPortalSignInDTO input)
            {
                throw new NotSupportedException();
            }
        }
    }
}
