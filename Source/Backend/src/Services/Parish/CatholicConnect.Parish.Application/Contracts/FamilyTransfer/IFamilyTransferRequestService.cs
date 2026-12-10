namespace CatholicConnect.Parish.Application.Contracts.FamilyTransfer
{
    /// <summary>
    /// Business logic of the family transfer requests (phase 16 step E): the member's Family Transfer page, the parish's Family Transfers page and the Transfer
    /// History of the Family History page. Every method returns ResultArgs with an explicit status code and a catalog message.
    /// </summary>
    public interface IFamilyTransferRequestService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the requests the parish sends or receives.
        /// </summary>
        /// <param name="query">The box, the status filter, the paging, search and sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetRequestsAsync(FamilyTransferQueryDTO query);

        /// <summary>
        /// Returns a request with the members it moves and its history.
        /// </summary>
        /// <param name="id">The request.</param>
        /// <returns>ResultArgs containing the details.</returns>
        Task<ResultArgs> GetRequestAsync(int id);

        /// <summary>
        /// Returns the requests of the signed-in member's own family.
        /// </summary>
        /// <returns>ResultArgs containing the requests.</returns>
        Task<ResultArgs> GetMyRequestsAsync();

        /// <summary>
        /// Returns one page of the parishes a family may move to.
        /// </summary>
        /// <param name="query">The paging and search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetDestinationsAsync(FamilyTransferDestinationQueryDTO query);

        /// <summary>
        /// Returns the Transfer History of a family of the parish.
        /// </summary>
        /// <param name="familyId">The family.</param>
        /// <returns>ResultArgs containing the movements.</returns>
        Task<ResultArgs> GetFamilyHistoryAsync(int familyId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a transfer request of parish staff for a family of the parish.
        /// </summary>
        /// <param name="input">The family and the request fields.</param>
        /// <returns>ResultArgs with the outcome and the request identifier.</returns>
        Task<ResultArgs> AddRequestAsync(FamilyTransferRequestDTO input);

        /// <summary>
        /// Adds a transfer request of the Head of Family for the own family.
        /// </summary>
        /// <param name="input">The request fields.</param>
        /// <returns>ResultArgs with the outcome and the request identifier.</returns>
        Task<ResultArgs> AddMyRequestAsync(MyFamilyTransferRequestDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Corrects and resubmits a returned request.
        /// </summary>
        /// <param name="input">The request and the corrected fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateRequestAsync(FamilyTransferUpdateDTO input);

        /// <summary>
        /// Cancels a request that is pending at the source or returned.
        /// </summary>
        /// <param name="input">The request.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> CancelRequestAsync(FamilyTransferItemDTO input);

        /// <summary>
        /// Approves a request for the source parish.
        /// </summary>
        /// <param name="input">The request and the optional note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ApproveRequestAsync(FamilyTransferDecisionDTO input);

        /// <summary>
        /// Returns a request for correction.
        /// </summary>
        /// <param name="input">The request and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ReturnRequestAsync(FamilyTransferReasonDTO input);

        /// <summary>
        /// Rejects a request.
        /// </summary>
        /// <param name="input">The request and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RejectRequestAsync(FamilyTransferReasonDTO input);

        /// <summary>
        /// Accepts a request for the destination parish: the family moves.
        /// </summary>
        /// <param name="input">The request and the optional note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AcceptRequestAsync(FamilyTransferDecisionDTO input);

        #endregion PUT Methods
    }
}
