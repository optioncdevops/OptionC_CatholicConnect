namespace CatholicConnect.Diocese.Infrastructure.Interfaces.PastorTransfer
{
    /// <summary>
    /// Repository interface for the Pastor Transfer page of the Diocese microservice.
    /// Repository Responsibility:
    /// - Declares the Diocese.usp_PastorTransfer_Manage calls used by PastorTransferService; every call is limited to UserContextData.DioceseId.
    /// </summary>
    public interface IPastorTransferRepository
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
        Task<PagedResult<PastorTransferSummaryResult>> GetPastorListAsync(PastorTransferQueryDTO query);

        /// <summary>
        /// Reads the parishes a person may be transferred to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Transfer To list of the Parish type.
        /// Request Flow: IPastorTransferService.GetParishListAsync() -> IPastorTransferRepository.GetParishListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The live main parishes of UserContextData.DioceseId, never a mission parish.
        /// Repository Interaction: Runs StoredProcedure.PastorTransferManage with ActionId DefaultNumber.Three (options) through IDapperHandler.QueryAsync.
        /// Response Details: The parishes as Id, Name and City.
        /// </remarks>
        /// <returns>The parishes of the diocese.</returns>
        Task<List<PastorTransferParishResult>> GetParishListAsync();

        /// <summary>
        /// Reads the clusters a person may be posted to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Transfer To lists when the Type of a row is "Cluster Parish".
        /// Request Flow: IPastorTransferService.GetClusterListAsync() -> IPastorTransferRepository.GetClusterListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The live clusters of UserContextData.DioceseId with their main parish.
        /// Repository Interaction: Runs StoredProcedure.PastorTransferManage with ActionId DefaultNumber.Four (cluster options) through IDapperHandler.QueryAsync.
        /// Response Details: The clusters as Id, Name and the main parish.
        /// </remarks>
        /// <returns>The clusters of the diocese.</returns>
        Task<List<PastorTransferClusterResult>> GetClusterListAsync();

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
        Task<PastorTransferOutcomeResult> TransferAsync(IReadOnlyList<PastorTransferMoveDTO> moves);

        #endregion POST Methods
    }
}
