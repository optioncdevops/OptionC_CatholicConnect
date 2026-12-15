namespace CatholicConnect.Parish.Infrastructure.Interfaces.FamilyFormation
{
    /// <summary>
    /// Data access of the family formation requests (Parish.usp_FamilyFormation_Manage, script 857). The parish, the user and the role are the signed-in user's
    /// (UserContextData).
    /// </summary>
    public interface IFamilyFormationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the requests awaiting the signed-in user's parish, or of every request involving it, with the total count.
        /// </summary>
        /// <param name="query">The list, the status filter, the paging, search and sort.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<FamilyFormationListResult>> GetRequestsAsync(FamilyFormationQueryDTO query);

        /// <summary>
        /// Reads a request with its two members and its history, when the caller's parish takes part in it.
        /// </summary>
        /// <param name="id">The request.</param>
        /// <returns>The details, or null.</returns>
        Task<FamilyFormationDetailResult?> GetRequestAsync(int id);

        /// <summary>
        /// Reads one page of the members of the signed-in user's parish who may take part in a formation, with the total count.
        /// </summary>
        /// <param name="query">The paging and search.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<FamilyFormationCandidateResult>> GetCandidatesAsync(FamilyFormationPickerQueryDTO query);

        /// <summary>
        /// Reads one page of the members of the partner parish who may take part in a formation, with the total count (every read audited).
        /// </summary>
        /// <param name="query">The partner parish and the paging and search.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<FamilyFormationCandidateResult>> GetPartnerCandidatesAsync(FamilyFormationPartnerCandidateQueryDTO query);

        /// <summary>
        /// Reads one page of the parishes of every diocese other than the signed-in user's, with the total count.
        /// </summary>
        /// <param name="query">The paging and search.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<FamilyFormationParishResult>> GetParishesAsync(FamilyFormationPickerQueryDTO query);

        /// <summary>
        /// Reads one page of the active households of the signed-in user's parish, with the total count.
        /// </summary>
        /// <param name="query">The paging and search.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<FamilyFormationHouseholdResult>> GetHouseholdsAsync(FamilyFormationPickerQueryDTO query);

        /// <summary>
        /// Reads the formations a family of the signed-in user's parish was a previous family or the new family of.
        /// </summary>
        /// <param name="familyId">The family.</param>
        /// <returns>The formations, latest first.</returns>
        Task<List<FamilyFormationListResult>> GetFamilyFormationsAsync(int familyId);

        /// <summary>
        /// Reads the lists of the request form: the relationships, the countries and states, and the parish's country and state.
        /// </summary>
        /// <returns>The lists.</returns>
        Task<FamilyFormationOptionsResult> GetOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a family formation request of parish staff.
        /// </summary>
        /// <param name="input">The two members, their relationships, the head, the destination and the new family's details.</param>
        /// <returns>The outcome and the request identifier.</returns>
        Task<FamilyFormationSaveResult> AddRequestAsync(FamilyFormationDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Cancels a pending request of the signed-in user's parish.
        /// </summary>
        /// <param name="id">The request.</param>
        /// <returns>The outcome.</returns>
        Task<FamilyFormationSaveResult> CancelRequestAsync(int id);

        /// <summary>
        /// Approves a request for the partner parish, or for the destination parish, which completes the formation.
        /// </summary>
        /// <param name="input">The request, the note, the new family's code and the household.</param>
        /// <returns>The outcome.</returns>
        Task<FamilyFormationSaveResult> ApproveRequestAsync(FamilyFormationApprovalDTO input);

        /// <summary>
        /// Rejects a request (the parish whose turn it is).
        /// </summary>
        /// <param name="input">The request and the reason.</param>
        /// <returns>The outcome.</returns>
        Task<FamilyFormationSaveResult> RejectRequestAsync(FamilyFormationRejectDTO input);

        #endregion PUT Methods
    }
}
