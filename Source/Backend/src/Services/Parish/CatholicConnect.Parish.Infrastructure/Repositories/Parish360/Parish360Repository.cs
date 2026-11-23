namespace CatholicConnect.Parish.Infrastructure.Repositories.Parish360
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IParish360Repository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Parish360_Get through IDapperHandler with the parish, the user and the role of UserContextData (the procedure decides what the role
    ///   may read); only Result DTOs leave this layer.
    /// </summary>
    public class Parish360Repository(IDapperHandler dapperHandler, UserContextData userContext): IParish360Repository
    {
        #region GET Methods

        /// <summary>
        /// Reads the 360 View of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish 360 View page.
        /// Request Flow: IParish360Service.GetParish360Async() -> IParish360Repository.GetAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the parish, the user and the role of the token; every result set is answered (empty when the parish is gone or the role may
        /// not read the section), so the grid is always read to its end.
        /// Repository Interaction: Runs StoredProcedure.Parish360Get through IDapperHandler.QueryMultipleAsync (seven result sets).
        /// Response Details: The 360 View without the logo, or null when the parish is gone.
        /// </remarks>
        /// <returns>The 360 View, or null.</returns>
        public async Task<Parish360Result?> GetAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            var view = await dapperHandler.QueryMultipleAsync(StoredProcedure.Parish360Get, parameters, async grid =>
            {
                var parish = await grid.ReadFirstOrDefaultAsync<DashboardParishResult>();
                var access = await grid.ReadFirstOrDefaultAsync<Parish360AccessResult>();
                var counts = await grid.ReadFirstOrDefaultAsync<Parish360CountResult>();
                var clergy = await grid.ReadAsync<ParishClergyResult>();
                var clusters = await grid.ReadAsync<MissionParishLinkResult>();
                var sacraments = await grid.ReadAsync<Parish360SacramentResult>();
                var activities = await grid.ReadAsync<ActivityCalendarResult>();
                return parish is null ? null : new Parish360Result
                {
                    Parish = parish,
                    Access = access ?? new Parish360AccessResult(),
                    Counts = counts ?? new Parish360CountResult(),
                    Clergy = [.. clergy],
                    Clusters = [.. clusters],
                    RecentSacraments = [.. sacraments],
                    UpcomingActivities = [.. activities]
                };
            }, CommandType.StoredProcedure);
            return view;
        }

        #endregion GET Methods
    }
}
