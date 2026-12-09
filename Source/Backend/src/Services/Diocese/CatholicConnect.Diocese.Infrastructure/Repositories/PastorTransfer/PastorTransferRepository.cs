namespace CatholicConnect.Diocese.Infrastructure.Repositories.PastorTransfer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPastorTransferRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_PastorTransfer_Manage through IDapperHandler, limited to UserContextData.DioceseId; only Result DTOs leave this layer.
    /// </summary>
    public class PastorTransferRepository(IDapperHandler dapperHandler, UserContextData userContext): IPastorTransferRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the pastors, associate pastors and assistant pastors of the diocese with the parish each serves.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the transfer list.
        /// Request Flow: IPastorTransferService.GetPastorListAsync() -> IPastorTransferRepository.GetPastorListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search, sort and the Type filter as given and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.PastorTransferManage with ActionId DefaultNumber.Two (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of PastorTransferSummaryResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the Type filter.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<PastorTransferSummaryResult>> GetPastorListAsync(PastorTransferQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.PastorTransfer.TransferType, (int?)query.TransferType, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.PastorTransferManage, parameters, async grid => new PagedResult<PastorTransferSummaryResult>
            {
                Items = [.. await grid.ReadAsync<PastorTransferSummaryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the parishes a person may be transferred to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Transfer To lists and the parish filter.
        /// Request Flow: IPastorTransferService.GetParishListAsync() -> IPastorTransferRepository.GetParishListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The live main parishes of UserContextData.DioceseId, never a mission parish.
        /// Repository Interaction: Runs StoredProcedure.PastorTransferManage with ActionId DefaultNumber.Three (options) through IDapperHandler.QueryAsync.
        /// Response Details: The parishes as Id, Name and City.
        /// </remarks>
        /// <returns>The parishes of the diocese.</returns>
        public async Task<List<PastorTransferParishResult>> GetParishListAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            var parishes = await dapperHandler.QueryAsync<PastorTransferParishResult>(StoredProcedure.PastorTransferManage, parameters, CommandType.StoredProcedure);
            return [.. parishes];
        }

        /// <summary>
        /// Reads the clusters a person may be posted to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Transfer To lists when the Type of a row is "Cluster Parish".
        /// Request Flow: IPastorTransferService.GetClusterListAsync() -> IPastorTransferRepository.GetClusterListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The live clusters of UserContextData.DioceseId with their main parish (a bounded list, returned whole).
        /// Repository Interaction: Runs StoredProcedure.PastorTransferManage with ActionId DefaultNumber.Four (cluster options) through IDapperHandler.QueryAsync.
        /// Response Details: The clusters as Id, Name and the main parish.
        /// </remarks>
        /// <returns>The clusters of the diocese.</returns>
        public async Task<List<PastorTransferClusterResult>> GetClusterListAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            var clusters = await dapperHandler.QueryAsync<PastorTransferClusterResult>(StoredProcedure.PastorTransferManage, parameters, CommandType.StoredProcedure);
            return [.. clusters];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Moves people between parishes, all or none.
        /// </summary>
        /// <remarks>
        /// Purpose: The Transfer button of the page.
        /// Request Flow: IPastorTransferService.TransferPastorsAsync() -> IPastorTransferRepository.TransferAsync() -> SQL Server.
        /// Validation Details: None; the service and the validator checked the shape of the moves, the procedure checks the data.
        /// Business Logic: Passes the moves as one JSON array, UserContextData.DioceseId and UserContextData.UserId as the person who transfers; one transaction.
        /// Repository Interaction: Runs StoredProcedure.PastorTransferManage with ActionId DefaultNumber.One (transfer) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The outcome row: the number of people moved or a negative PastorTransferStatus code, and the person a code is about.
        /// </remarks>
        /// <param name="moves">The moves of the transfer.</param>
        /// <returns>The outcome of the transfer.</returns>
        public async Task<PastorTransferOutcomeResult> TransferAsync(IReadOnlyList<PastorTransferMoveDTO> moves)
        {
            ArgumentNullException.ThrowIfNull(moves);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.PastorTransfer.Moves, CommonMethods.SerializeObject(moves), DbType.String);
            parameters.Add(Params.PastorTransfer.TransferredBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QueryFirstOrDefaultAsync<PastorTransferOutcomeResult>(StoredProcedure.PastorTransferManage, parameters, CommandType.StoredProcedure);
            return outcome ?? new PastorTransferOutcomeResult { Result = (int)PastorTransferStatus.Collided };
        }

        #endregion POST Methods
    }
}
