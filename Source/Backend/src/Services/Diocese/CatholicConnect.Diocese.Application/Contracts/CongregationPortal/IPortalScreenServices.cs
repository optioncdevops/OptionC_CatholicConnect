namespace CatholicConnect.Diocese.Application.Contracts.CongregationPortal
{
    /// <summary>
    /// The members of the Congregation portal (RC7): the list, the member with the person, add (creates the religious person, RC18), update, unlink, transfer and its history.
    /// </summary>
    public interface IPortalMemberService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the members in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMemberListAsync(PortalMemberQueryDTO query);

        /// <summary>
        /// Returns one member with the religious person.
        /// </summary>
        /// <param name="id">The member identifier.</param>
        /// <returns>ResultArgs containing the member.</returns>
        Task<ResultArgs> GetMemberByIdAsync(int id);

        /// <summary>
        /// Returns the moves of a member between dioceses, newest first.
        /// </summary>
        /// <param name="memberId">The member identifier.</param>
        /// <returns>ResultArgs containing the moves.</returns>
        Task<ResultArgs> GetTransferHistoryAsync(int memberId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates the religious person in the presence's diocese and the membership (RC18).
        /// </summary>
        /// <param name="input">The presence, the person and the membership fields.</param>
        /// <returns>ResultArgs with the new member id.</returns>
        Task<ResultArgs> AddMemberAsync(PortalMemberDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the person and the membership of a member in the token's scope.
        /// </summary>
        /// <param name="input">The member and its new fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateMemberAsync(PortalMemberUpdateDTO input);

        /// <summary>
        /// Moves a member to the congregation's presence in another diocese (RC18).
        /// </summary>
        /// <param name="input">The member, the target presence, the day and a note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> TransferMemberAsync(PortalMemberTransferDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Unlinks a member in the token's scope.
        /// </summary>
        /// <param name="id">The member identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteMemberAsync(int id);

        #endregion DELETE Methods
    }

    /// <summary>
    /// The formation of the Congregation portal (RC7): the members in formation, a member's formation rows, the stages, and the add, change and delete of a row.
    /// </summary>
    public interface IPortalFormationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the members in formation in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetFormationListAsync(PortalFormationQueryDTO query);

        /// <summary>
        /// Returns the formation rows of a member in the token's scope.
        /// </summary>
        /// <param name="id">The member identifier.</param>
        /// <returns>ResultArgs containing the member and its rows.</returns>
        Task<ResultArgs> GetMemberFormationAsync(int id);

        /// <summary>
        /// Returns the active formation stages of the congregation's type.
        /// </summary>
        /// <returns>ResultArgs containing the stages.</returns>
        Task<ResultArgs> GetStageOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes a formation row of a member in the token's scope.
        /// </summary>
        /// <param name="input">The member, the row (null for a new one) and its fields.</param>
        /// <returns>ResultArgs with the row id.</returns>
        Task<ResultArgs> SaveMemberFormationAsync(PortalFormationRowDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a formation row of a member in the token's scope.
        /// </summary>
        /// <param name="id">The formation row identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteMemberFormationAsync(int id);

        #endregion DELETE Methods
    }

    /// <summary>
    /// The assignments of the Congregation portal (RC7): the list, one assignment, the target options, add (kinds 3 to 5 start Pending, RC19), update, end and delete.
    /// </summary>
    public interface IPortalAssignmentService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the assignments in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetAssignmentListAsync(PortalAssignmentQueryDTO query);

        /// <summary>
        /// Returns one assignment in the token's scope.
        /// </summary>
        /// <param name="id">The assignment identifier.</param>
        /// <returns>ResultArgs containing the assignment.</returns>
        Task<ResultArgs> GetAssignmentByIdAsync(int id);

        /// <summary>
        /// Returns the targets, roles and countries of a kind for a presence in the token's scope.
        /// </summary>
        /// <param name="query">The presence, the kind and the name prefix.</param>
        /// <returns>ResultArgs containing the options.</returns>
        Task<ResultArgs> GetTargetOptionsAsync(CongregationAssignmentTargetQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an assignment to a member in the token's scope.
        /// </summary>
        /// <param name="input">The member and the assignment fields.</param>
        /// <returns>ResultArgs with the new id.</returns>
        Task<ResultArgs> AddAssignmentAsync(CongregationAssignmentDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an assignment in the token's scope.
        /// </summary>
        /// <param name="input">The assignment and its new fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAssignmentAsync(CongregationAssignmentUpdateDTO input);

        /// <summary>
        /// Ends an assignment in the token's scope.
        /// </summary>
        /// <param name="input">The assignment and the end date.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> EndAssignmentAsync(CongregationAssignmentEndDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an assignment in the token's scope.
        /// </summary>
        /// <param name="id">The assignment identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAssignmentAsync(int id);

        #endregion DELETE Methods
    }

    /// <summary>
    /// The away and abroad records of the Congregation portal (RC7): the list, one absence, the options, add, update, record return and delete.
    /// </summary>
    public interface IPortalAbsenceService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the absences in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetAbsenceListAsync(PortalAbsenceQueryDTO query);

        /// <summary>
        /// Returns one absence in the token's scope.
        /// </summary>
        /// <param name="id">The absence identifier.</param>
        /// <returns>ResultArgs containing the absence.</returns>
        Task<ResultArgs> GetAbsenceByIdAsync(int id);

        /// <summary>
        /// Returns the purposes, the countries and the country of a presence's diocese.
        /// </summary>
        /// <param name="query">The optional presence.</param>
        /// <returns>ResultArgs containing the options.</returns>
        Task<ResultArgs> GetAbsenceOptionsAsync(PortalAbsenceOptionQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records an absence of a member in the token's scope.
        /// </summary>
        /// <param name="input">The member and the absence fields.</param>
        /// <returns>ResultArgs with the new id.</returns>
        Task<ResultArgs> AddAbsenceAsync(CongregationAbsenceDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an absence in the token's scope.
        /// </summary>
        /// <param name="input">The absence and its new fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAbsenceAsync(CongregationAbsenceUpdateDTO input);

        /// <summary>
        /// Records the return of an absence in the token's scope.
        /// </summary>
        /// <param name="input">The absence and the return date.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RecordReturnAsync(CongregationAbsenceReturnDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an absence in the token's scope.
        /// </summary>
        /// <param name="id">The absence identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAbsenceAsync(int id);

        #endregion DELETE Methods
    }

    /// <summary>
    /// The works of the Congregation portal (RC7, a Provincial): the list, one work, the options, add, update and delete.
    /// </summary>
    public interface IPortalWorkService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the works in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetWorkListAsync(PortalWorkQueryDTO query);

        /// <summary>
        /// Returns one work in the token's scope.
        /// </summary>
        /// <param name="id">The work identifier.</param>
        /// <returns>ResultArgs containing the work.</returns>
        Task<ResultArgs> GetWorkByIdAsync(int id);

        /// <summary>
        /// Returns the work types and the parishes of a presence's diocese.
        /// </summary>
        /// <param name="query">The optional presence and the parish name prefix.</param>
        /// <returns>ResultArgs containing the options.</returns>
        Task<ResultArgs> GetWorkOptionsAsync(PortalWorkOptionQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a work to a presence in the token's scope.
        /// </summary>
        /// <param name="input">The presence and the work fields.</param>
        /// <returns>ResultArgs with the new id.</returns>
        Task<ResultArgs> AddWorkAsync(CongregationWorkDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a work in the token's scope.
        /// </summary>
        /// <param name="input">The work and its new fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateWorkAsync(CongregationWorkUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a work in the token's scope.
        /// </summary>
        /// <param name="id">The work identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteWorkAsync(int id);

        #endregion DELETE Methods
    }

    /// <summary>
    /// The parish links of the Congregation portal (RC7, a Provincial): the list with the approval, and the proposal of a new link (Pending, RC19).
    /// </summary>
    public interface IPortalParishService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the parish links in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetParishListAsync(PortalParishQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Proposes a parish link of a presence in the token's scope.
        /// </summary>
        /// <param name="input">The presence, the parish, the kind, the start and a note.</param>
        /// <returns>ResultArgs with the new id.</returns>
        Task<ResultArgs> ProposeParishAsync(PortalParishProposeDTO input);

        #endregion POST Methods
    }
}
