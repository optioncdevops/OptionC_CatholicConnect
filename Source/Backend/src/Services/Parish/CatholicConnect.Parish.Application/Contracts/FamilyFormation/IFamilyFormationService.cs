namespace CatholicConnect.Parish.Application.Contracts.FamilyFormation
{
    /// <summary>
    /// Business logic of the family formation requests (phase 16 step F): the Family Formations page of the parishes and the Family Formation section of the
    /// Family History page. Every method returns ResultArgs with an explicit status code and a catalog message.
    /// </summary>
    public interface IFamilyFormationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the requests awaiting the parish, or of every request involving it.
        /// </summary>
        /// <param name="query">The list, the status filter, the paging, search and sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetRequestsAsync(FamilyFormationQueryDTO query);

        /// <summary>
        /// Returns a request with its two members and its history.
        /// </summary>
        /// <param name="id">The request.</param>
        /// <returns>ResultArgs containing the details.</returns>
        Task<ResultArgs> GetRequestAsync(int id);

        /// <summary>
        /// Returns one page of the members of the parish who may take part in a formation.
        /// </summary>
        /// <param name="query">The paging and search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetCandidatesAsync(FamilyFormationPickerQueryDTO query);

        /// <summary>
        /// Returns one page of the members of the partner parish who may take part in a formation.
        /// </summary>
        /// <param name="query">The partner parish and the paging and search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetPartnerCandidatesAsync(FamilyFormationPartnerCandidateQueryDTO query);

        /// <summary>
        /// Returns one page of the parishes of every diocese other than the caller's.
        /// </summary>
        /// <param name="query">The paging and search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetParishesAsync(FamilyFormationPickerQueryDTO query);

        /// <summary>
        /// Returns one page of the active households of the parish.
        /// </summary>
        /// <param name="query">The paging and search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetHouseholdsAsync(FamilyFormationPickerQueryDTO query);

        /// <summary>
        /// Returns the formations a family of the parish was a previous family or the new family of.
        /// </summary>
        /// <param name="familyId">The family.</param>
        /// <returns>ResultArgs containing the formations.</returns>
        Task<ResultArgs> GetFamilyFormationsAsync(int familyId);

        /// <summary>
        /// Returns the lists of the request form.
        /// </summary>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a family formation request of parish staff.
        /// </summary>
        /// <param name="input">The two members, their relationships, the head, the destination and the new family's details.</param>
        /// <returns>ResultArgs with the outcome and the request identifier.</returns>
        Task<ResultArgs> AddRequestAsync(FamilyFormationDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Cancels a pending request of the parish.
        /// </summary>
        /// <param name="input">The request.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> CancelRequestAsync(FamilyFormationItemDTO input);

        /// <summary>
        /// Approves a request for the partner parish, or for the destination parish, which completes the formation.
        /// </summary>
        /// <param name="input">The request, the note, the new family's code and the household.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ApproveRequestAsync(FamilyFormationApprovalDTO input);

        /// <summary>
        /// Rejects a request (the parish whose turn it is).
        /// </summary>
        /// <param name="input">The request and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RejectRequestAsync(FamilyFormationRejectDTO input);

        #endregion PUT Methods
    }
}
