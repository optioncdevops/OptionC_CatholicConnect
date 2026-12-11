namespace CatholicConnect.Diocese.Application.Contracts.PastorTransfer
{
    /// <summary>
    /// Service contract for the Pastor Transfer page of the signed-in user's diocese.
    /// Acts as the business-logic layer between PastorTransferController and IPastorTransferRepository.
    /// </summary>
    public interface IPastorTransferService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's pastors, associate pastors and assistant pastors with the parish each serves.
        /// </summary>
        /// <remarks>
        /// Purpose: The transfer list (paged, sorted and searched on the server, optionally limited to one parish).
        /// Request Flow: PastorTransferController.GetTransferPastors() -> IPastorTransferService.GetPastorListAsync() -> IPastorTransferRepository.GetPastorListAsync().
        /// Validation Details: PastorTransferQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Adds the time in post of every row as text, computed from the date the open posting started; an empty page is a normal answer.
        /// Repository Interaction: Calls IPastorTransferRepository.GetPastorListAsync().
        /// Response Details: ResultArgs with a PagedResult of PastorTransferSummaryResult, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the Type filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetPastorListAsync(PastorTransferQueryDTO query);

        /// <summary>
        /// Returns the parishes a person may be transferred to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Transfer To list of the Parish type.
        /// Request Flow: PastorTransferController.GetTransferParishes() -> IPastorTransferService.GetParishListAsync() -> IPastorTransferRepository.GetParishListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None; the procedure lists the live main parishes of the diocese.
        /// Repository Interaction: Calls IPastorTransferRepository.GetParishListAsync().
        /// Response Details: ResultArgs with the list of PastorTransferParishResult, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the parishes.</returns>
        Task<ResultArgs> GetParishListAsync();

        /// <summary>
        /// Returns the clusters a person may be posted to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Transfer To lists when the Type of a row is "Cluster Parish".
        /// Request Flow: PastorTransferController.GetTransferClusters() -> IPastorTransferService.GetClusterListAsync() -> IPastorTransferRepository.GetClusterListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None; the procedure lists the live clusters of the diocese with their main parish.
        /// Repository Interaction: Calls IPastorTransferRepository.GetClusterListAsync().
        /// Response Details: ResultArgs with the list of PastorTransferClusterResult, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the clusters.</returns>
        Task<ResultArgs> GetClusterListAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Transfers people between parishes, all or none.
        /// </summary>
        /// <remarks>
        /// Purpose: The Transfer button of the page.
        /// Request Flow: PastorTransferController.TransferPastors() -> IPastorTransferService.TransferPastorsAsync() -> IPastorTransferRepository.TransferAsync().
        /// Validation Details: PastorTransferDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the outcome of the procedure to a status and a catalog message (PastorTransferStatusMap): success, no change, a refused move naming the person, or a collision.
        /// Repository Interaction: Calls IPastorTransferRepository.TransferAsync().
        /// Response Details: ResultArgs with the number of people moved; UnAuthorized; UnprocessableEntity; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The moves of the transfer.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> TransferPastorsAsync(PastorTransferDTO input);

        #endregion POST Methods
    }
}
