namespace CatholicConnect.Diocese.Infrastructure.Repositories.Cluster
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IClusterRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_Cluster_Manage through IDapperHandler, limited to UserContextData.DioceseId; only Result DTOs leave this layer.
    /// </summary>
    public class ClusterRepository(IDapperHandler dapperHandler, UserContextData userContext): IClusterRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the diocese's clusters.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the cluster list.
        /// Request Flow: IClusterService.GetClusterListAsync() -> IClusterRepository.GetClusterListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search, sort and the parish filter as given; reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.ClusterManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ClusterSummaryResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<ClusterSummaryResult>> GetClusterListAsync(ClusterQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.ParishId, query.ParishId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ClusterManage, parameters, async grid => new PagedResult<ClusterSummaryResult>
            {
                Items = [.. await grid.ReadAsync<ClusterSummaryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one cluster of the diocese with its parishes and the clergy serving it.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the cluster edit form.
        /// Request Flow: IClusterService.GetClusterByIdAsync() -> IClusterRepository.GetClusterByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId, so a cluster of another diocese is not found; reads the cluster, its parishes and its clergy in one round trip.
        /// Repository Interaction: Runs StoredProcedure.ClusterManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The cluster, or null.
        /// </remarks>
        /// <param name="id">The cluster identifier.</param>
        /// <returns>The cluster or null.</returns>
        public async Task<ClusterResult?> GetClusterByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var cluster = await dapperHandler.QueryMultipleAsync(StoredProcedure.ClusterManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<ClusterResult>();
                List<ClusterParishResult> parishes = [.. await grid.ReadAsync<ClusterParishResult>()];
                List<ClusterClergyResult> clergy = [.. await grid.ReadAsync<ClusterClergyResult>()];
                if (header is not null)
                {
                    header.Parishes = parishes;
                    header.Clergy = clergy;
                }

                return header;
            }, CommandType.StoredProcedure);
            return cluster;
        }

        /// <summary>
        /// Reads the lists of the cluster form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parishes, Main Parish and Parish Priest lists and the Id setting.
        /// Request Flow: IClusterService.GetClusterOptionsAsync() -> IClusterRepository.GetClusterOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Reads the three result sets (parishes, code setting, pastors) in one round trip.
        /// Repository Interaction: Runs StoredProcedure.ClusterManage with ActionId DefaultNumber.Six (form lists) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The lists of the form.
        /// </remarks>
        /// <returns>The lists of the form.</returns>
        public async Task<ClusterOptionsResult> GetClusterOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.ClusterManage, parameters, async grid =>
            {
                List<ClusterParishOptionResult> parishes = [.. await grid.ReadAsync<ClusterParishOptionResult>()];
                var setting = await grid.ReadSingleAsync<CodeSettingResult>();
                List<ClusterPastorOptionResult> pastors = [.. await grid.ReadAsync<ClusterPastorOptionResult>()];
                return new ClusterOptionsResult { Parishes = parishes, Pastors = pastors, IsAutoCode = setting.IsAutoCode, Prefix = setting.Prefix };
            }, CommandType.StoredProcedure);
            return options;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a cluster to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IClusterService.AddClusterAsync() -> IClusterRepository.AddClusterAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese, the parishes as one JSON array, the parish priest and UserContextData.UserId as CreatedBy.
        /// Repository Interaction: Runs StoredProcedure.ClusterManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The outcome row: the new identifier or a negative ClusterSaveStatus, and the parish a code -4 is about.
        /// </remarks>
        /// <param name="input">The values of the new cluster.</param>
        /// <returns>The outcome of the add.</returns>
        public async Task<ClusterSaveOutcomeResult> AddClusterAsync(ClusterDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Code, input.Code, DbType.String, size: ClusterLimits.CodeMaxLength);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: ClusterLimits.NameMaxLength);
            parameters.Add(Params.Cluster.MainParishId, input.MainParishId, DbType.Int32);
            parameters.Add(Params.Cluster.ParishIds, CommonMethods.SerializeObject(input.ParishIds), DbType.String, size: SqlSize.Max);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: SqlSize.Max);
            parameters.Add(Params.Common.PastorId, input.PastorId, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QueryFirstOrDefaultAsync<ClusterSaveOutcomeResult>(StoredProcedure.ClusterManage, parameters, CommandType.StoredProcedure);
            return outcome ?? new ClusterSaveOutcomeResult { Result = (int)ClusterSaveStatus.NotFound };
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a cluster of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IClusterService.UpdateClusterAsync() -> IClusterRepository.UpdateClusterAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese, the parishes as one JSON array, the parish priest (null releases the current one) and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.ClusterManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The outcome row: 1, 0 or a negative ClusterSaveStatus, and the parish a code -4 is about.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome of the update.</returns>
        public async Task<ClusterSaveOutcomeResult> UpdateClusterAsync(ClusterUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: ClusterLimits.NameMaxLength);
            parameters.Add(Params.Cluster.MainParishId, input.MainParishId, DbType.Int32);
            parameters.Add(Params.Cluster.ParishIds, CommonMethods.SerializeObject(input.ParishIds), DbType.String, size: SqlSize.Max);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: SqlSize.Max);
            parameters.Add(Params.Common.PastorId, input.PastorId, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QueryFirstOrDefaultAsync<ClusterSaveOutcomeResult>(StoredProcedure.ClusterManage, parameters, CommandType.StoredProcedure);
            return outcome ?? new ClusterSaveOutcomeResult { Result = (int)ClusterSaveStatus.NotFound };
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a cluster of the diocese; its parishes are free again.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: IClusterService.DeleteClusterAsync() -> IClusterRepository.DeleteClusterAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.ClusterManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: ClusterSaveStatus.Done, NotFound or HasClergy.
        /// </remarks>
        /// <param name="id">The cluster identifier.</param>
        /// <returns>The result code of the procedure.</returns>
        public async Task<ClusterSaveStatus> DeleteClusterAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ClusterManage, parameters, CommandType.StoredProcedure);
            return (ClusterSaveStatus)status;
        }

        #endregion DELETE Methods
    }
}
