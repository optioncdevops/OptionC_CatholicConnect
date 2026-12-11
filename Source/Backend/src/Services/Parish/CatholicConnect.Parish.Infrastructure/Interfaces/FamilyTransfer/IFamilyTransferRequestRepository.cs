namespace CatholicConnect.Parish.Infrastructure.Interfaces.FamilyTransfer
{
    /// <summary>
    /// Data access of the family transfer requests (Parish.usp_FamilyTransferRequest_Manage, script 855). The parish, the user and the role are the signed-in
    /// user's (UserContextData).
    /// </summary>
    public interface IFamilyTransferRequestRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the requests the signed-in user's parish sends or receives, with the total count.
        /// </summary>
        /// <param name="query">The box, the status filter, the paging, search and sort.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<FamilyTransferListResult>> GetRequestsAsync(FamilyTransferQueryDTO query);

        /// <summary>
        /// Reads a request with the members it moves and its history, when the caller may see it.
        /// </summary>
        /// <param name="id">The request.</param>
        /// <returns>The details, or null.</returns>
        Task<FamilyTransferDetailResult?> GetRequestAsync(int id);

        /// <summary>
        /// Reads the requests of the signed-in member's own family.
        /// </summary>
        /// <returns>The requests, latest first.</returns>
        Task<List<MyFamilyTransferResult>> GetMyRequestsAsync();

        /// <summary>
        /// Reads one page of the parishes a family may move to, with the total count.
        /// </summary>
        /// <param name="query">The paging and search.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<FamilyTransferDestinationResult>> GetDestinationsAsync(FamilyTransferDestinationQueryDTO query);

        /// <summary>
        /// Reads the Transfer History of a family of the signed-in user's parish.
        /// </summary>
        /// <param name="familyId">The family.</param>
        /// <returns>The movements, latest first.</returns>
        Task<List<FamilyTransferRecordResult>> GetFamilyHistoryAsync(int familyId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a transfer request of parish staff for a family of the parish.
        /// </summary>
        /// <param name="input">The family, the destination, the reason, the proposed date and the remarks.</param>
        /// <returns>The outcome and the request identifier.</returns>
        Task<FamilyTransferSaveResult> AddRequestAsync(FamilyTransferRequestDTO input);

        /// <summary>
        /// Adds a transfer request of the Head of Family for the own family.
        /// </summary>
        /// <param name="input">The destination, the reason, the proposed date and the remarks.</param>
        /// <returns>The outcome and the request identifier.</returns>
        Task<FamilyTransferSaveResult> AddMyRequestAsync(MyFamilyTransferRequestDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Corrects and resubmits a returned request.
        /// </summary>
        /// <param name="input">The request and the corrected fields.</param>
        /// <returns>The outcome.</returns>
        Task<FamilyTransferSaveResult> UpdateRequestAsync(FamilyTransferUpdateDTO input);

        /// <summary>
        /// Cancels a request that is pending at the source or returned.
        /// </summary>
        /// <param name="id">The request.</param>
        /// <returns>The outcome.</returns>
        Task<FamilyTransferSaveResult> CancelRequestAsync(int id);

        /// <summary>
        /// Approves a request for the source parish.
        /// </summary>
        /// <param name="input">The request and the optional note.</param>
        /// <returns>The outcome.</returns>
        Task<FamilyTransferSaveResult> ApproveRequestAsync(FamilyTransferDecisionDTO input);

        /// <summary>
        /// Returns a request for correction (the parish whose turn it is).
        /// </summary>
        /// <param name="input">The request and the reason.</param>
        /// <returns>The outcome.</returns>
        Task<FamilyTransferSaveResult> ReturnRequestAsync(FamilyTransferReasonDTO input);

        /// <summary>
        /// Rejects a request (the parish whose turn it is).
        /// </summary>
        /// <param name="input">The request and the reason.</param>
        /// <returns>The outcome.</returns>
        Task<FamilyTransferSaveResult> RejectRequestAsync(FamilyTransferReasonDTO input);

        /// <summary>
        /// Accepts a request for the destination parish: the family moves.
        /// </summary>
        /// <param name="input">The request and the optional note.</param>
        /// <returns>The outcome.</returns>
        Task<FamilyTransferSaveResult> AcceptRequestAsync(FamilyTransferDecisionDTO input);

        #endregion PUT Methods
    }
}
