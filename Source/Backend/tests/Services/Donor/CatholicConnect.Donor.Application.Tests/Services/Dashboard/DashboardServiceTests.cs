namespace CatholicConnect.Donor.Application.Tests.Services.Dashboard
{
    /// <summary>
    /// Tests of DashboardService: each read answers 200 "Data Retrieved Successfully." with the repository's data (also when it is empty), passes
    /// the user or the organisation of UserContextData to the repository, and answers a logged 500 for an exception.
    /// </summary>
    public class DashboardServiceTests
    {
        private readonly FakeDashboardRepository _repository = new();

        private readonly RecordingLogger<DashboardService> _logger = new();

        /// <summary>Builds the service as user 12 in organisation 1030.</summary>
        /// <returns>The service.</returns>
        private DashboardService Service()
        {
            return new DashboardService(_repository, new UserContextData { UserId = 12, OrganizationId = 1030, RoleId = 3 }, _logger);
        }

        /// <summary>The Donor dashboard answers the data and reads it for the token's user.</summary>
        [Fact]
        public async Task GetDonorDashboard_AnswersTheData_ForTheTokenUser()
        {
            _repository.DonorDashboard = new DonorDashboardResult
            {
                Totals = new DonorDashboardTotalResult { YearToDateAmount = 25m, OverallAmount = 100m, GiftQuantity = 3, GiftAmount = 40m, ActiveEventCount = 2, CommitmentCount = 1 },
                RecentDonations = [new DashboardDonationResult { SourceId = 1, RecordId = 9, EventName = "Gala", PaymentMethod = "By CC", Amount = 25m }],
                RecentCommitments = [new CommitmentResult { KindId = 2, DonationId = 4, GiftName = "Cash", Amount = 10m }],
                EventInvitations = [new DashboardInvitationResult { SharedId = 5, EventId = 7, GroupName = "Family" }]
            };

            var result = await Service().GetDonorDashboardAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var data = Assert.IsType<DonorDashboardResult>(result.ResultData);
            Assert.Equal(100m, data.Totals.OverallAmount);
            Assert.Equal(1, data.Totals.CommitmentCount);
            Assert.Equal("By CC", Assert.Single(data.RecentDonations).PaymentMethod);
            Assert.Equal(4, Assert.Single(data.RecentCommitments).DonationId);
            Assert.Equal(5, Assert.Single(data.EventInvitations).SharedId);
            Assert.Equal([nameof(IDashboardRepository.GetDonorDashboardAsync)], _repository.Calls);
            Assert.Equal([12], _repository.Ids);
        }

        /// <summary>The Admin dashboard answers the data and reads it for the token's organisation.</summary>
        [Fact]
        public async Task GetAdminDashboard_AnswersTheData_ForTheTokenOrganisation()
        {
            _repository.AdminDashboard = new AdminDashboardResult
            {
                Funds = new DashboardAmountResult { OverallAmount = 500m },
                Counts = new AdminDashboardCountResult { DonorsOverall = 8, RetentionOverall = 87.5m, LicenceDaysLeft = 9 },
                NextEvent = new DashboardEventAmountResult { EventId = 3, EventName = "Run", TargetAmount = 1000m },
                UpcomingEvents = [new DashboardEventAmountResult { EventId = 3 }],
                TopDonors = [new DashboardTopDonorResult { DonorId = 7, DonorName = "Doe, Jane", FundsRaised = 300m }],
                TargetExceeded = [new DashboardEventAmountResult { EventId = 2, RaisedAmount = 1200m, TargetAmount = 1000m }],
                Chart = [new DashboardChartResult { EventId = 2, MonthNumber = 1, Amount = 50m }]
            };

            var result = await Service().GetAdminDashboardAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var data = Assert.IsType<AdminDashboardResult>(result.ResultData);
            Assert.Equal(87.5m, data.Counts.RetentionOverall);
            Assert.Equal(9, data.Counts.LicenceDaysLeft);
            Assert.Equal(3, data.NextEvent!.EventId);
            Assert.Equal(300m, Assert.Single(data.TopDonors).FundsRaised);
            Assert.Equal(1200m, Assert.Single(data.TargetExceeded).RaisedAmount);
            Assert.Equal(50m, Assert.Single(data.Chart).Amount);
            Assert.Equal([1030], _repository.Ids);
        }

        /// <summary>The Super Admin counters answer the data with no user or organisation passed.</summary>
        [Fact]
        public async Task GetSuperAdminDashboard_AnswersTheCounters()
        {
            _repository.SuperAdminDashboard = new SuperAdminDashboardResult { OverallCount = 40, YearToDateCount = 6 };

            var result = await Service().GetSuperAdminDashboardAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var data = Assert.IsType<SuperAdminDashboardResult>(result.ResultData);
            Assert.Equal(40, data.OverallCount);
            Assert.Equal(6, data.YearToDateCount);
            Assert.Equal([nameof(IDashboardRepository.GetSuperAdminDashboardAsync)], _repository.Calls);
            Assert.Empty(_repository.Ids);
        }

        /// <summary>The notifications answer the items and the count and are read for the token's user.</summary>
        [Fact]
        public async Task GetNotifications_AnswersTheItems_ForTheTokenUser()
        {
            _repository.Notifications = new DashboardNotificationResult { Items = [new DashboardNotificationRowResult { GroupId = 4, GroupName = "Friends", InvitedOn = new DateTime(2026, 11, 1) }], TotalCount = 23 };

            var result = await Service().GetNotificationsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var data = Assert.IsType<DashboardNotificationResult>(result.ResultData);
            Assert.Equal(23, data.TotalCount);
            Assert.Equal("Friends", Assert.Single(data.Items).GroupName);
            Assert.Equal([12], _repository.Ids);
        }

        /// <summary>Empty dashboards are a success: empty lists, no next event, zero counts.</summary>
        [Fact]
        public async Task EmptyData_IsASuccess()
        {
            ResultArgs[] results = [await Service().GetDonorDashboardAsync(), await Service().GetAdminDashboardAsync(), await Service().GetSuperAdminDashboardAsync(), await Service().GetNotificationsAsync()];

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.Success, result.StatusCode);
                Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            });
            var donor = Assert.IsType<DonorDashboardResult>(results[0].ResultData);
            Assert.Empty(donor.RecentDonations);
            Assert.Empty(donor.RecentCommitments);
            Assert.Empty(donor.EventInvitations);
            var admin = Assert.IsType<AdminDashboardResult>(results[1].ResultData);
            Assert.Null(admin.NextEvent);
            Assert.Null(admin.Counts.LicenceDaysLeft);
            Assert.Empty(admin.UpcomingEvents);
            Assert.Empty(admin.Chart);
            Assert.Equal(0, Assert.IsType<SuperAdminDashboardResult>(results[2].ResultData).OverallCount);
            var bell = Assert.IsType<DashboardNotificationResult>(results[3].ResultData);
            Assert.Empty(bell.Items);
            Assert.Equal(0, bell.TotalCount);
        }

        /// <summary>An exception answers 500 with the catalog text and is logged with the dashboard, the user and the organisation.</summary>
        [Fact]
        public async Task Exception_AnswersALogged500()
        {
            _repository.Throws = true;

            ResultArgs[] results = [await Service().GetDonorDashboardAsync(), await Service().GetAdminDashboardAsync(), await Service().GetSuperAdminDashboardAsync(), await Service().GetNotificationsAsync()];

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
                Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
                Assert.Null(result.ResultData);
            });
            Assert.Equal(["The Donor dashboard of user 12 in organisation 1030 failed.", "The Admin dashboard of user 12 in organisation 1030 failed.", "The Super Admin dashboard of user 12 in organisation 1030 failed.", "The Notifications dashboard of user 12 in organisation 1030 failed."], _logger.Messages);
        }
    }
}
