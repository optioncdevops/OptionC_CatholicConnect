namespace CatholicConnect.Diocese.Infrastructure.Interfaces.CongregationPortal
{
    /// <summary>
    /// Data access of the houses of the Congregation portal (dbo.usp_CongregationPortalHouse_Manage, script 393): the scope (congregation, province, Local Superior's house) comes
    /// from the token (UserContextData), never from the request.
    /// </summary>
    public interface IPortalHouseRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the houses in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort, presence and active values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<PortalHouseListResult>> GetListAsync(PortalHouseQueryDTO query);

        /// <summary>
        /// Reads one house in the token's scope.
        /// </summary>
        /// <param name="id">The house identifier.</param>
        /// <returns>The house, or null when it is not in scope.</returns>
        Task<CongregationHouseDetailResult?> GetByIdAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a house to a presence in scope.
        /// </summary>
        /// <param name="input">The presence and the house fields.</param>
        /// <returns>The new identifier, or a CongregationHouseOutcome.</returns>
        Task<int> AddAsync(CongregationHouseDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a house in scope.
        /// </summary>
        /// <param name="input">The house and its new fields.</param>
        /// <returns>A CongregationHouseOutcome.</returns>
        Task<int> UpdateAsync(CongregationHouseUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a house in scope (refused with current residents).
        /// </summary>
        /// <param name="id">The house identifier.</param>
        /// <returns>A CongregationHouseOutcome.</returns>
        Task<int> DeleteAsync(int id);

        #endregion DELETE Methods
    }

    /// <summary>
    /// Data access of the members of the Congregation portal (dbo.usp_CongregationPortalMember_Manage, scripts 394 and 402), always in the token's scope.
    /// </summary>
    public interface IPortalMemberRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the members in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort, presence, house and status values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<PortalMemberListResult>> GetListAsync(PortalMemberQueryDTO query);

        /// <summary>
        /// Reads one member with the religious person.
        /// </summary>
        /// <param name="id">The member identifier.</param>
        /// <returns>The member, or null when it is not in scope.</returns>
        Task<PortalMemberResult?> GetByIdAsync(int id);

        /// <summary>
        /// Reads the moves of a member between dioceses, newest first.
        /// </summary>
        /// <param name="memberId">The member identifier.</param>
        /// <returns>The moves (empty when the member is not in scope).</returns>
        Task<IReadOnlyList<PortalMemberTransferResult>> GetTransferHistoryAsync(int memberId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates the religious person in the presence's diocese and the membership in one transaction.
        /// </summary>
        /// <param name="input">The presence, the person and the membership fields.</param>
        /// <returns>The new member identifier, or a PortalMemberOutcome.</returns>
        Task<int> AddAsync(PortalMemberDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the person and the membership of a member in scope.
        /// </summary>
        /// <param name="input">The member and its new fields.</param>
        /// <returns>A PortalMemberOutcome.</returns>
        Task<int> UpdateAsync(PortalMemberUpdateDTO input);

        /// <summary>
        /// Moves a member to another presence of the congregation (RC18).
        /// </summary>
        /// <param name="input">The member, the target presence, the day and a note.</param>
        /// <returns>A PortalTransferOutcome.</returns>
        Task<int> TransferAsync(PortalMemberTransferDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Unlinks a member in scope (the open assignments end; the person row stays).
        /// </summary>
        /// <param name="id">The member identifier.</param>
        /// <returns>A CongregationMemberOutcome.</returns>
        Task<int> DeleteAsync(int id);

        #endregion DELETE Methods
    }

    /// <summary>
    /// Data access of the formation of the Congregation portal (dbo.usp_CongregationPortalFormation_Manage, script 395), always in the token's scope.
    /// </summary>
    public interface IPortalFormationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the members in formation in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort, presence and stage values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<PortalFormationListResult>> GetListAsync(PortalFormationQueryDTO query);

        /// <summary>
        /// Reads the formation rows of a member in scope.
        /// </summary>
        /// <param name="id">The member identifier.</param>
        /// <returns>The member with its rows, or null when it is not in scope.</returns>
        Task<CongregationMemberFormationResult?> GetMemberHistoryAsync(int id);

        /// <summary>
        /// Reads the active formation stages of the congregation's type.
        /// </summary>
        /// <returns>The stages.</returns>
        Task<IReadOnlyList<CongregationLookupOptionResult>> GetStageOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes a formation row of a member in scope.
        /// </summary>
        /// <param name="input">The member, the row (null for a new one) and its fields.</param>
        /// <returns>The row identifier, or a PortalFormationOutcome.</returns>
        Task<int> SaveRowAsync(PortalFormationRowDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a formation row of a member in scope.
        /// </summary>
        /// <param name="id">The formation row identifier.</param>
        /// <returns>A PortalFormationOutcome.</returns>
        Task<int> DeleteRowAsync(int id);

        #endregion DELETE Methods
    }

    /// <summary>
    /// Data access of the assignments of the Congregation portal (dbo.usp_CongregationPortalAssignment_Manage, script 396), always in the token's scope.
    /// </summary>
    public interface IPortalAssignmentRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the assignments in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<PortalAssignmentResult>> GetListAsync(PortalAssignmentQueryDTO query);

        /// <summary>
        /// Reads one assignment in scope.
        /// </summary>
        /// <param name="id">The assignment identifier.</param>
        /// <returns>The assignment, or null when it is not in scope.</returns>
        Task<PortalAssignmentResult?> GetByIdAsync(int id);

        /// <summary>
        /// Reads the targets, roles and countries of a kind for a presence in scope.
        /// </summary>
        /// <param name="query">The presence, the kind and the name prefix.</param>
        /// <returns>The three lists (empty outside the scope).</returns>
        Task<CongregationAssignmentOptionsResult> GetTargetOptionsAsync(CongregationAssignmentTargetQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an assignment to a member in scope (kinds 3 to 5 start Pending).
        /// </summary>
        /// <param name="input">The member and the assignment fields.</param>
        /// <returns>The new identifier, or a CongregationAssignmentOutcome.</returns>
        Task<int> AddAsync(CongregationAssignmentDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an assignment in scope (the approval rule of script 396).
        /// </summary>
        /// <param name="input">The assignment and its new fields.</param>
        /// <returns>A CongregationAssignmentOutcome.</returns>
        Task<int> UpdateAsync(CongregationAssignmentUpdateDTO input);

        /// <summary>
        /// Ends an assignment in scope.
        /// </summary>
        /// <param name="input">The assignment and the end date.</param>
        /// <returns>A CongregationAssignmentOutcome.</returns>
        Task<int> EndAsync(CongregationAssignmentEndDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an assignment in scope.
        /// </summary>
        /// <param name="id">The assignment identifier.</param>
        /// <returns>A CongregationAssignmentOutcome.</returns>
        Task<int> DeleteAsync(int id);

        #endregion DELETE Methods
    }

    /// <summary>
    /// Data access of the away and abroad records of the Congregation portal (dbo.usp_CongregationPortalAbsence_Manage, script 397), always in the token's scope.
    /// </summary>
    public interface IPortalAbsenceRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the absences in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<PortalAbsenceResult>> GetListAsync(PortalAbsenceQueryDTO query);

        /// <summary>
        /// Reads one absence in scope.
        /// </summary>
        /// <param name="id">The absence identifier.</param>
        /// <returns>The absence, or null when it is not in scope.</returns>
        Task<PortalAbsenceResult?> GetByIdAsync(int id);

        /// <summary>
        /// Reads the purposes, the countries and the country of a presence's diocese.
        /// </summary>
        /// <param name="query">The optional presence.</param>
        /// <returns>The options.</returns>
        Task<CongregationAbsenceOptionsResult> GetOptionsAsync(PortalAbsenceOptionQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records an absence of a member in scope.
        /// </summary>
        /// <param name="input">The member and the absence fields.</param>
        /// <returns>The new identifier, or a CongregationAbsenceOutcome.</returns>
        Task<int> AddAsync(CongregationAbsenceDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an absence in scope.
        /// </summary>
        /// <param name="input">The absence and its new fields.</param>
        /// <returns>A CongregationAbsenceOutcome.</returns>
        Task<int> UpdateAsync(CongregationAbsenceUpdateDTO input);

        /// <summary>
        /// Records the return of an absence in scope.
        /// </summary>
        /// <param name="input">The absence and the return date.</param>
        /// <returns>A CongregationAbsenceOutcome.</returns>
        Task<int> RecordReturnAsync(CongregationAbsenceReturnDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an absence in scope.
        /// </summary>
        /// <param name="id">The absence identifier.</param>
        /// <returns>A CongregationAbsenceOutcome.</returns>
        Task<int> DeleteAsync(int id);

        #endregion DELETE Methods
    }

    /// <summary>
    /// Data access of the works of the Congregation portal (dbo.usp_CongregationPortalWork_Manage, script 398), always in the token's scope.
    /// </summary>
    public interface IPortalWorkRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the works in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<PortalWorkListResult>> GetListAsync(PortalWorkQueryDTO query);

        /// <summary>
        /// Reads one work in scope.
        /// </summary>
        /// <param name="id">The work identifier.</param>
        /// <returns>The work, or null when it is not in scope.</returns>
        Task<CongregationWorkDetailResult?> GetByIdAsync(int id);

        /// <summary>
        /// Reads the work types and the parishes of a presence's diocese.
        /// </summary>
        /// <param name="query">The optional presence and the parish name prefix.</param>
        /// <returns>The options.</returns>
        Task<PortalWorkOptionsResult> GetOptionsAsync(PortalWorkOptionQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a work to a presence in scope.
        /// </summary>
        /// <param name="input">The presence and the work fields.</param>
        /// <returns>The new identifier, or a CongregationWorkOutcome.</returns>
        Task<int> AddAsync(CongregationWorkDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a work in scope.
        /// </summary>
        /// <param name="input">The work and its new fields.</param>
        /// <returns>A CongregationWorkOutcome.</returns>
        Task<int> UpdateAsync(CongregationWorkUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a work in scope (refused with current assignments).
        /// </summary>
        /// <param name="id">The work identifier.</param>
        /// <returns>A CongregationWorkOutcome.</returns>
        Task<int> DeleteAsync(int id);

        #endregion DELETE Methods
    }

    /// <summary>
    /// Data access of the parish links of the Congregation portal (dbo.usp_CongregationPortalParish_Manage, script 399), always in the token's scope.
    /// </summary>
    public interface IPortalParishRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the parish links in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<PortalParishResult>> GetListAsync(PortalParishQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Proposes a parish link of a presence in scope (Pending).
        /// </summary>
        /// <param name="input">The presence, the parish, the kind, the start and a note.</param>
        /// <returns>The new identifier, or a CongregationParishOutcome.</returns>
        Task<int> ProposeAsync(PortalParishProposeDTO input);

        #endregion POST Methods
    }
}
