namespace CatholicConnect.Parish.Infrastructure.Repositories.Dashboard
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDashboardRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Dashboard_Get through IDapperHandler with the parish, the user and the role of UserContextData (the procedure decides what the role
    ///   may read); only Result DTOs leave this layer.
    /// </summary>
    public class DashboardRepository(IDapperHandler dapperHandler, UserContextData userContext): IDashboardRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the dashboard of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the dashboard page.
        /// Request Flow: IDashboardService.GetDashboardAsync() -> IDashboardRepository.GetAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the parish, the user and the role of the token; every result set is answered (empty when the parish is gone or the role may
        /// not read the section), so the grid is always read to its end.
        /// Repository Interaction: Runs StoredProcedure.DashboardGet through IDapperHandler.QueryMultipleAsync (seven result sets).
        /// Response Details: The dashboard without the announcements, or null when the parish is gone.
        /// </remarks>
        /// <returns>The dashboard, or null.</returns>
        public async Task<DashboardResult?> GetAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            var dashboard = await dapperHandler.QueryMultipleAsync(StoredProcedure.DashboardGet, parameters, async grid =>
            {
                var parish = await grid.ReadFirstOrDefaultAsync<DashboardParishResult>();
                var access = await grid.ReadFirstOrDefaultAsync<DashboardAccessResult>();
                var tiles = await grid.ReadAsync<DashboardTileResult>();
                var banners = await grid.ReadAsync<BannerImageResult>();
                var cards = await grid.ReadAsync<DashboardConnectCardResult>();
                var ministries = await grid.ReadAsync<DashboardMinistryResult>();
                var institutions = await grid.ReadAsync<DashboardInstitutionResult>();
                return parish is null ? null : new DashboardResult
                {
                    Parish = parish,
                    Access = access ?? new DashboardAccessResult(),
                    Tiles = [.. tiles],
                    Banners = [.. banners],
                    ConnectCards = [.. cards],
                    Ministries = [.. ministries],
                    Institutions = [.. institutions]
                };
            }, CommandType.StoredProcedure);
            return dashboard;
        }

        /// <summary>
        /// Reads the time zone of the diocese of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The clock of the dashboard.
        /// Request Flow: IDashboardService.GetParishClockAsync() -> IDashboardRepository.GetTimeZoneIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the parish of the token.
        /// Repository Interaction: Runs QueryText.ParishTimeZone through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The IANA id, or null when the diocese has none or the parish is gone.
        /// </remarks>
        /// <returns>The IANA id, or null.</returns>
        public async Task<string?> GetTimeZoneIdAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            string? timeZoneId = await dapperHandler.QueryFirstOrDefaultAsync<string>(QueryText.ParishTimeZone, parameters, CommandType.Text);
            return timeZoneId;
        }

        #endregion GET Methods
    }
}
