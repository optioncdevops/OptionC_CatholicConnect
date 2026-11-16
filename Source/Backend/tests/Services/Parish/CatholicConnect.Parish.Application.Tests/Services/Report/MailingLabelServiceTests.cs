namespace CatholicConnect.Parish.Application.Tests.Services.Report
{
    /// <summary>
    /// Tests for <see cref="MailingLabelService"/>: the labels passed through with the cap of ReportLimits.LabelRowsMax, none is a success, more than the cap
    /// refused with 422, no user, the logged failure.
    /// </summary>
    public class MailingLabelServiceTests
    {
        private readonly FakeMailingLabelRepository _repository = new();
        private readonly RecordingLogger<MailingLabelService> _logger = new();

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private MailingLabelService Service(UserContextData? user = null)
        {
            return new MailingLabelService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>The labels are answered with the query and the cap passed on.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMailingLabelsAsync_AnswersTheLabels()
        {
            var query = new MailingLabelQueryDTO { Target = MailingLabelTarget.Members, Format = MailingLabelFormat.NameWithAddress };

            var result = await Service().GetMailingLabelsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Labels, result.ResultData);
            Assert.Same(query, _repository.ReceivedQuery);
            Assert.Equal(ReportLimits.LabelRowsMax, _repository.ReceivedMaxRows);
            Assert.Equal(3000, ReportLimits.LabelRowsMax);
        }

        /// <summary>No label is a success with an empty list.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMailingLabelsAsync_None_IsASuccess()
        {
            _repository.Labels = [];

            var result = await Service().GetMailingLabelsAsync(new MailingLabelQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(Assert.IsType<List<MailingLabelResult>>(result.ResultData));
        }

        /// <summary>Exactly the cap is answered; one more is refused with 422 and no labels.</summary>
        /// <param name="count">The number of labels the repository answers.</param>
        /// <param name="code">The expected status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ReportLimits.LabelRowsMax, ErrorCodes.Success)]
        [InlineData(ReportLimits.LabelRowsMax + 1, ErrorCodes.UnprocessableEntity)]
        public async Task GetMailingLabelsAsync_Cap(int count, int code)
        {
            _repository.Labels = [.. Enumerable.Range(1, count).Select(id => new MailingLabelResult { Id = id, AddressTo = "X" })];

            var result = await Service().GetMailingLabelsAsync(new MailingLabelQueryDTO());

            Assert.Equal(code, result.StatusCode);
            if (code == ErrorCodes.UnprocessableEntity)
            {
                Assert.Equal(ParishMessages.MailingLabelTooMany, result.StatusMessage);
                Assert.Equal("Too Many Labels To Print At Once (More Than 3,000). Choose A Smaller Group.", result.StatusMessage);
                Assert.Null(result.ResultData);
            }
        }

        /// <summary>A request without a user is refused without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var result = await Service(TestUsers.Anonymous()).GetMailingLabelsAsync(new MailingLabelQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>A repository failure answers InternalServerError and is logged with its template.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;

            var result = await Service().GetMailingLabelsAsync(new MailingLabelQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal([ParishLogMessages.MailingLabelFailed], _logger.Entries.Where(entry => entry.Level == LogLevel.Error).Select(entry => entry.Template ?? string.Empty));
        }
    }
}
