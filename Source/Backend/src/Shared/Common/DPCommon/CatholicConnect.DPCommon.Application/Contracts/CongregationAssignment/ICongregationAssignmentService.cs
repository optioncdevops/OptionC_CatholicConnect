namespace CatholicConnect.DPCommon.Application.Contracts.CongregationAssignment
{
    /// <summary>
    /// Business operations of the assignments of the members of a congregation present in a diocese (Assignments tabs of Congregation Details and Member Details of both
    /// menus, decision RC7). Every method takes the type of the calling menu; the scope is the signed-in user's diocese.
    /// </summary>
    public interface ICongregationAssignmentService
    {
        /// <summary>
        /// Returns one page of the assignments of a presence or of a member.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence or the member, paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetListAsync(CongregationType type, CongregationAssignmentQueryDTO query);

        /// <summary>
        /// Returns one assignment.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The assignment identifier.</param>
        /// <returns>ResultArgs containing the assignment.</returns>
        Task<ResultArgs> GetByIdAsync(CongregationType type, int id);

        /// <summary>
        /// Returns the targets, the roles and (kind 6) the countries of one kind.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, the kind and the search text.</param>
        /// <returns>ResultArgs containing the options.</returns>
        Task<ResultArgs> GetTargetOptionsAsync(CongregationType type, CongregationAssignmentTargetQueryDTO query);

        /// <summary>
        /// Returns the active job roles of one institution of the diocese for the Job Role select of the assignment dialog (kind 2 Institution).
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence and the institution.</param>
        /// <returns>ResultArgs containing the job roles.</returns>
        Task<ResultArgs> GetJobRoleOptionsAsync(CongregationType type, CongregationAssignmentJobRoleQueryDTO query);

        /// <summary>
        /// Adds an assignment to a member.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The member and the assignment fields.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddAsync(CongregationType type, CongregationAssignmentDTO input);

        /// <summary>
        /// Updates an assignment.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The assignment and its fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(CongregationType type, CongregationAssignmentUpdateDTO input);

        /// <summary>
        /// Ends an assignment.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The assignment and its end date.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> EndAsync(CongregationType type, CongregationAssignmentEndDTO input);

        /// <summary>
        /// Deletes an assignment.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The assignment identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(CongregationType type, int id);
    }
}
