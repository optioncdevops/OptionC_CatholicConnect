namespace CatholicConnect.Donor.Infrastructure.Repositories.Dashboard
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDashboardRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_Dashboard_Manage through IDapperHandler with the names of Params and reads its result sets in one call per action; the
    ///   user and the organisation are the token's, passed by the service (the legacy dashboards took them from the browser).
    /// </summary>
    public class DashboardRepository(IDapperHandler dapperHandler): IDashboardRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the Donor dashboard of one donor.
        /// </summary>
        /// <remarks>
        /// Purpose: The totals, the 10 newest donations, the 10 newest commitments and the 5 newest event invitations (legacy
        /// Donor.FetchDonorDashboardDetails).
        /// Request Flow: DashboardService -> DashboardRepository.GetDonorDashboardAsync() -> Donor.usp_Dashboard_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes @UserId.
        /// Repository Interaction: Donor.usp_Dashboard_Manage ActionId 1 (DefaultNumber.One) through IDapperHandler.QueryMultipleAsync, 4 result sets.
        /// Response Details: A DonorDashboardResult (zero totals when the first result set is empty).
        /// </remarks>
        /// <param name="userId">The donor (the token's user).</param>
        /// <returns>The dashboard.</returns>
        public async Task<DonorDashboardResult> GetDonorDashboardAsync(int userId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            var dashboard = await dapperHandler.QueryMultipleAsync(StoredProcedure.DashboardManage, parameters, async grid => new DonorDashboardResult
            {
                Totals = await grid.ReadFirstOrDefaultAsync<DonorDashboardTotalResult>() ?? new DonorDashboardTotalResult(),
                RecentDonations = [.. await grid.ReadAsync<DashboardDonationResult>()],
                RecentCommitments = [.. await grid.ReadAsync<CommitmentResult>()],
                EventInvitations = [.. await grid.ReadAsync<DashboardInvitationResult>()]
            }, CommandType.StoredProcedure);
            return dashboard;
        }

        /// <summary>
        /// Returns the Admin dashboard of one organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The funds, the counts, the next and upcoming events, the top donors, the target-exceeded events and the chart (legacy
        /// Donor.GetAdminDashboardDetails).
        /// Request Flow: DashboardService -> DashboardRepository.GetAdminDashboardAsync() -> Donor.usp_Dashboard_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes @OrgId.
        /// Repository Interaction: Donor.usp_Dashboard_Manage ActionId 2 (DefaultNumber.Two) through IDapperHandler.QueryMultipleAsync, 7 result sets.
        /// Response Details: An AdminDashboardResult (NextEvent null when the third result set is empty).
        /// </remarks>
        /// <param name="organizationId">The organisation (the token's).</param>
        /// <returns>The dashboard.</returns>
        public async Task<AdminDashboardResult> GetAdminDashboardAsync(int organizationId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.OrgId, organizationId, DbType.Int32);
            var dashboard = await dapperHandler.QueryMultipleAsync(StoredProcedure.DashboardManage, parameters, async grid => new AdminDashboardResult
            {
                Funds = await grid.ReadFirstOrDefaultAsync<DashboardAmountResult>() ?? new DashboardAmountResult(),
                Counts = await grid.ReadFirstOrDefaultAsync<AdminDashboardCountResult>() ?? new AdminDashboardCountResult(),
                NextEvent = await grid.ReadFirstOrDefaultAsync<DashboardEventAmountResult>(),
                UpcomingEvents = [.. await grid.ReadAsync<DashboardEventAmountResult>()],
                TopDonors = [.. await grid.ReadAsync<DashboardTopDonorResult>()],
                TargetExceeded = [.. await grid.ReadAsync<DashboardEventAmountResult>()],
                Chart = [.. await grid.ReadAsync<DashboardChartResult>()]
            }, CommandType.StoredProcedure);
            return dashboard;
        }

        /// <summary>
        /// Returns the Super Admin organisation counters.
        /// </summary>
        /// <remarks>
        /// Purpose: Total Organizations Associated and Newly Joined Organizations (legacy dbo.GetSuperAdminDashboardDetails).
        /// Request Flow: DashboardService -> DashboardRepository.GetSuperAdminDashboardAsync() -> Donor.usp_Dashboard_Manage.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Donor.usp_Dashboard_Manage ActionId 3 (DefaultNumber.Three) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: A SuperAdminDashboardResult (zeros when no row came back).
        /// </remarks>
        /// <returns>The counters.</returns>
        public async Task<SuperAdminDashboardResult> GetSuperAdminDashboardAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            var counters = await dapperHandler.QueryFirstOrDefaultAsync<SuperAdminDashboardResult>(StoredProcedure.DashboardManage, parameters, CommandType.StoredProcedure);
            return counters ?? new SuperAdminDashboardResult();
        }

        /// <summary>
        /// Returns the notification bell of one donor.
        /// </summary>
        /// <remarks>
        /// Purpose: The 20 newest unread group invitations and the count of all of them.
        /// Request Flow: DashboardService -> DashboardRepository.GetNotificationsAsync() -> Donor.usp_Dashboard_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes @UserId.
        /// Repository Interaction: Donor.usp_Dashboard_Manage ActionId 4 (DefaultNumber.Four) through IDapperHandler.QueryMultipleAsync, 2 result sets.
        /// Response Details: A DashboardNotificationResult.
        /// </remarks>
        /// <param name="userId">The donor (the token's user).</param>
        /// <returns>The notifications.</returns>
        public async Task<DashboardNotificationResult> GetNotificationsAsync(int userId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            var notifications = await dapperHandler.QueryMultipleAsync(StoredProcedure.DashboardManage, parameters, async grid => new DashboardNotificationResult
            {
                Items = [.. await grid.ReadAsync<DashboardNotificationRowResult>()],
                TotalCount = await grid.ReadSingleAsync<int>()
            }, CommandType.StoredProcedure);
            return notifications;
        }

        #endregion GET Methods
    }
}
