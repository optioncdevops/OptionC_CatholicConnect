namespace CatholicConnect.Congregation.Application.Contracts.Assignment
{
    /// <summary>
    /// The assignments of the Congregation portal (RC7): the list, one assignment, the target options, add (kinds 3 to 5 start Pending, RC19), update, end and delete.
    /// </summary>
    public interface IAssignmentService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the assignments in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetAssignmentListAsync(AssignmentQueryDTO query);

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

        /// <summary>
        /// Returns the active job roles of one institution of the diocese of a presence in the token's scope (kind 2 Institution).
        /// </summary>
        /// <param name="query">The presence and the institution.</param>
        /// <returns>ResultArgs containing the job roles.</returns>
        Task<ResultArgs> GetJobRoleOptionsAsync(CongregationAssignmentJobRoleQueryDTO query);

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
}
