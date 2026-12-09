namespace CatholicConnect.Congregation.Infrastructure.Interfaces.Assignment
{
    /// <summary>
    /// Data access of the assignments of the Congregation portal (Congregation.usp_Assignment_Manage, script 396), always in the token's scope.
    /// </summary>
    public interface IAssignmentRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the assignments in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<AssignmentResult>> GetListAsync(AssignmentQueryDTO query);

        /// <summary>
        /// Reads one assignment in scope.
        /// </summary>
        /// <param name="id">The assignment identifier.</param>
        /// <returns>The assignment, or null when it is not in scope.</returns>
        Task<AssignmentResult?> GetByIdAsync(int id);

        /// <summary>
        /// Reads the targets, roles and countries of a kind for a presence in scope.
        /// </summary>
        /// <param name="query">The presence, the kind and the name prefix.</param>
        /// <returns>The three lists (empty outside the scope).</returns>
        Task<CongregationAssignmentOptionsResult> GetTargetOptionsAsync(CongregationAssignmentTargetQueryDTO query);

        /// <summary>
        /// Reads the active job roles of one institution of the diocese of a presence in scope (kind 2 Institution, IN32).
        /// </summary>
        /// <param name="query">The presence and the institution.</param>
        /// <returns>The job roles (empty outside the scope).</returns>
        Task<IReadOnlyList<CongregationLookupOptionResult>> GetJobRoleOptionsAsync(CongregationAssignmentJobRoleQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an assignment to a member in scope (kinds 4 and 5, and kind 2 unless the institution is the congregation's own, start Pending).
        /// </summary>
        /// <param name="input">The member and the assignment fields.</param>
        /// <returns>The new identifier, or a CongregationAssignmentOutcome.</returns>
        Task<int> AddAsync(CongregationAssignmentDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an assignment in scope (the approval rule of script 641).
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
}
