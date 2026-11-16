namespace CatholicConnect.Diocese.Application.Tests.Services.Dashboard
{
    /// <summary>
    /// Tests for <see cref="DashboardService"/>: the dashboard is the procedure's answer, the announcements are chosen through the announcement list (the one visibility rule), the ones that
    /// have not started yet are dropped, at most five are shown and each gets its text from the procedure; a request without a user and a failure answer their statuses.
    /// </summary>
    public class DashboardServiceTests
    {
        private readonly FakeDashboardRepository _repository = new();
        private readonly FakeAnnouncementListRepository _announcements = new();

        private DashboardService Service(UserContextData? user = null)
        {
            return new DashboardService(_repository, _announcements, user ?? TestUsers.SignedIn(), NullLogger<DashboardService>.Instance);
        }

        private static AnnouncementSummaryResult Summary(int id, int daysFromToday)
        {
            return new AnnouncementSummaryResult { Id = id, Title = $"Title {id}", DateFrom = DateTime.UtcNow.Date.AddDays(daysFromToday), DateTo = null, PostTo = "All" };
        }

        [Fact]
        public async Task GetDashboardAsync_Success_ReturnsTheDashboardWithItsCountsPeopleAndMessage()
        {
            _repository.Dashboard = new DashboardResult
            {
                Counts = new DashboardCountsResult { Parishes = 12, Families = null },
                CanSeePeople = true,
                Birthdays = [new DashboardBirthdayResult { Name = "Anna Zed", TurningAge = 56 }],
                Jubilees = [new DashboardJubileeResult { Name = "Bob Yan", Years = 25, JubileeName = "Silver" }],
                BishopMessage = new DashboardBishopMessageResult { Message = "Peace." }
            };

            var result = await Service().GetDashboardAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var dashboard = Assert.IsType<DashboardResult>(result.ResultData);
            Assert.Equal(12, dashboard.Counts.Parishes);
            Assert.Null(dashboard.Counts.Families);
            Assert.True(dashboard.CanSeePeople);
            Assert.Equal("Anna Zed", Assert.Single(dashboard.Birthdays).Name);
            Assert.Equal("Silver", Assert.Single(dashboard.Jubilees).JubileeName);
            Assert.Equal("Peace.", dashboard.BishopMessage!.Message);
        }

        [Fact]
        public async Task GetDashboardAsync_ReadsTheFirstPageOfTheAnnouncementListForTheSignedInUser()
        {
            await Service().GetDashboardAsync();

            Assert.Equal(1, _announcements.Calls);
            Assert.Equal(1, _announcements.LastQuery!.PageNumber);
            Assert.Equal(10, _announcements.LastQuery.PageSize);
            Assert.Null(_announcements.LastQuery.FromDate);
            Assert.Null(_announcements.LastQuery.ToDate);
        }

        [Fact]
        public async Task GetDashboardAsync_Announcements_AreMergedWithTheirTextByIdInTheOrderOfTheList()
        {
            _announcements.Items = [Summary(5, -1), Summary(3, 0)];
            _repository.Dashboard.Announcements = [new DashboardAnnouncementResult { Id = 3, Content = "Text three" }, new DashboardAnnouncementResult { Id = 5, Content = "Text five" }];

            var result = await Service().GetDashboardAsync();

            var dashboard = Assert.IsType<DashboardResult>(result.ResultData);
            Assert.Equal([5, 3], dashboard.Announcements.Select(item => item.Id));
            Assert.Equal(["Text five", "Text three"], dashboard.Announcements.Select(item => item.Content));
            Assert.Equal(["Title 5", "Title 3"], dashboard.Announcements.Select(item => item.Title));
            Assert.Equal("All", dashboard.Announcements[0].PostTo);
            Assert.Equal([5, 3], _repository.LastIds);
        }

        [Fact]
        public async Task GetDashboardAsync_AnnouncementThatHasNotStartedYet_IsLeftOut()
        {
            _announcements.Items = [Summary(9, 3), Summary(8, 1), Summary(7, 0), Summary(6, -4)];

            var result = await Service().GetDashboardAsync();

            var dashboard = Assert.IsType<DashboardResult>(result.ResultData);
            Assert.Equal([7, 6], dashboard.Announcements.Select(item => item.Id));
            Assert.Equal([7, 6], _repository.LastIds);
        }

        [Fact]
        public async Task GetDashboardAsync_MoreThanFiveStartedAnnouncements_ShowsTheFirstFive()
        {
            _announcements.Items = [.. Enumerable.Range(1, 8).Select(id => Summary(id, -id))];

            var result = await Service().GetDashboardAsync();

            var dashboard = Assert.IsType<DashboardResult>(result.ResultData);
            Assert.Equal([1, 2, 3, 4, 5], dashboard.Announcements.Select(item => item.Id));
        }

        [Fact]
        public async Task GetDashboardAsync_AnnouncementWithoutAText_HasAnEmptyText()
        {
            _announcements.Items = [Summary(4, 0)];

            var result = await Service().GetDashboardAsync();

            var dashboard = Assert.IsType<DashboardResult>(result.ResultData);
            Assert.Equal(string.Empty, Assert.Single(dashboard.Announcements).Content);
        }

        [Fact]
        public async Task GetDashboardAsync_NoAnnouncements_AsksTheProcedureWithAnEmptyIdList()
        {
            var result = await Service().GetDashboardAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(_repository.LastIds!);
            Assert.Empty(Assert.IsType<DashboardResult>(result.ResultData).Announcements);
        }

        [Fact]
        public async Task GetDashboardAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetDashboardAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
            Assert.Equal(0, _announcements.Calls);
        }

        [Fact]
        public async Task GetDashboardAsync_DashboardRepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetDashboardAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetDashboardAsync_AnnouncementListThrows_ReturnsInternalServerError()
        {
            _announcements.Throws = true;

            var result = await Service().GetDashboardAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }
    }
}
