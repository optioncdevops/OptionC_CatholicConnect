namespace CatholicConnect.Event.Application.Tests.Services.Dashboard
{
    /// <summary>
    /// Tests for <see cref="DashboardService"/>: the success answer with the exact code and message, an empty parish, the unauthenticated refusal and the exception path.
    /// </summary>
    public class DashboardServiceTests
    {
        /// <summary>
        /// Hand-written fake of the dashboard repository: returns the configured result or throws.
        /// </summary>
        private sealed class FakeDashboardRepository: IDashboardRepository
        {
            /// <summary>
            /// Gets or sets the result the repository returns.
            /// </summary>
            public DashboardResult Dashboard { get; set; } = new DashboardResult();

            /// <summary>
            /// Gets or sets a value indicating whether the repository throws.
            /// </summary>
            public bool Throws { get; set; }

            /// <summary>
            /// Gets the number of calls of GetDashboardAsync.
            /// </summary>
            public int Calls { get; private set; }

            /// <summary>
            /// Counts the call, then throws or returns the configured result.
            /// </summary>
            /// <returns>The configured result.</returns>
            public Task<DashboardResult> GetDashboardAsync()
            {
                Calls++;
                if (Throws)
                {
                    throw new InvalidOperationException("The database is down.");
                }

                return Task.FromResult(Dashboard);
            }

            /// <summary>
            /// Gets or sets the entries the repository returns for the calendar.
            /// </summary>
            public List<CalendarEventResult> Calendar { get; set; } = [];

            /// <summary>
            /// Gets the number of calls of GetCalendarAsync.
            /// </summary>
            public int CalendarCalls { get; private set; }

            /// <summary>
            /// Counts the call, then throws or returns the configured entries.
            /// </summary>
            /// <param name="query">The window of dates.</param>
            /// <returns>The configured entries.</returns>
            public Task<List<CalendarEventResult>> GetCalendarAsync(CalendarQueryDTO query)
            {
                CalendarCalls++;
                if (Throws)
                {
                    throw new InvalidOperationException("The database is down.");
                }

                return Task.FromResult(Calendar);
            }
        }

        private readonly FakeDashboardRepository _repository = new();

        private DashboardService Service(UserContextData? user = null)
        {
            return new DashboardService(_repository, user ?? TestUsers.SignedIn(), NullLogger<DashboardService>.Instance);
        }

        [Fact]
        public async Task GetDashboardAsync_SignedInUser_ReturnsTheFigures()
        {
            _repository.Dashboard = new DashboardResult
            {
                TotalEvents = 4,
                UpcomingEvents = 2,
                Revenue = [new DashboardRevenueResult { CurrencyCode = "USD", Amount = 120.50m }],
                NextEvents = [new DashboardEventResult { Id = 7, Name = "Retreat" }],
                TotalSpeakers = 3,
                TotalSponsors = 2,
                Income = [new DashboardIncomeResult { CurrencyCode = "USD", DonationAmount = 50m, SponsorAmount = 25m }],
                Tasks = [new DashboardTaskResult { Id = 9, EventId = 7, EventName = "Retreat", Title = "Book The Hall", IsOverdue = true }]
            };

            var result = await Service().GetDashboardAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Dashboard, result.ResultData);
            var dashboard = Assert.IsType<DashboardResult>(result.ResultData);
            Assert.Equal(3, dashboard.TotalSpeakers);
            Assert.Equal(2, dashboard.TotalSponsors);
            Assert.Equal(75m, dashboard.Income[0].DonationAmount + dashboard.Income[0].SponsorAmount);
            Assert.True(dashboard.Tasks[0].IsOverdue);
            Assert.Equal(1, _repository.Calls);
        }

        [Fact]
        public async Task GetDashboardAsync_ParishWithoutEvents_ReturnsZerosAndSuccess()
        {
            var result = await Service().GetDashboardAsync();

            var dashboard = Assert.IsType<DashboardResult>(result.ResultData);
            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(0, dashboard.TotalEvents);
            Assert.Empty(dashboard.Revenue);
            Assert.Empty(dashboard.NextEvents);
            Assert.Empty(dashboard.Income);
            Assert.Empty(dashboard.Tasks);
            Assert.Equal(0, dashboard.TotalSpeakers);
        }

        [Fact]
        public async Task GetDashboardAsync_NoSignedInUser_ReturnsUnAuthorizedAndReadsNothing()
        {
            var result = await Service(new UserContextData()).GetDashboardAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetDashboardAsync_RepositoryThrows_ReturnsInternalServerErrorWithoutTheExceptionText()
        {
            _repository.Throws = true;

            var result = await Service().GetDashboardAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.DoesNotContain("database", result.StatusMessage, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task GetCalendarAsync_SignedInUser_ReturnsTheEntries()
        {
            _repository.Calendar = [new CalendarEventResult { Id = 7, Name = "Retreat" }];

            var result = await Service().GetCalendarAsync(new CalendarQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Calendar, result.ResultData);
            Assert.Equal(1, _repository.CalendarCalls);
        }

        [Fact]
        public async Task GetCalendarAsync_WindowWithoutEvents_ReturnsAnEmptyListAndSuccess()
        {
            var result = await Service().GetCalendarAsync(new CalendarQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(Assert.IsType<List<CalendarEventResult>>(result.ResultData));
        }

        [Fact]
        public async Task GetCalendarAsync_NoSignedInUser_ReturnsUnAuthorizedAndReadsNothing()
        {
            var result = await Service(new UserContextData()).GetCalendarAsync(new CalendarQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.CalendarCalls);
        }

        [Fact]
        public async Task GetCalendarAsync_RepositoryThrows_ReturnsInternalServerErrorWithoutTheExceptionText()
        {
            _repository.Throws = true;

            var result = await Service().GetCalendarAsync(new CalendarQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.DoesNotContain("database", result.StatusMessage, StringComparison.OrdinalIgnoreCase);
        }
    }
}
