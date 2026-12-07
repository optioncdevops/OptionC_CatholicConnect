namespace CatholicConnect.DPCommon.Infrastructure.Interfaces.CongregationAssignment
{
    /// <summary>
    /// Data access of the assignments of the members of a congregation present in a diocese (dbo.usp_CongregationAssignment_Manage, decision RC7). Every call is limited to
    /// the signed-in user's diocese and to the type of the calling menu; an assignment or member of another diocese or type is not found.
    /// </summary>
    public interface ICongregationAssignmentRepository
    {
        /// <summary>
        /// Reads one page of the assignments of a presence or of a member.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence or the member, paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CongregationAssignmentListResult>> GetListAsync(CongregationType type, CongregationAssignmentQueryDTO query);

        /// <summary>
        /// Reads one assignment.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The assignment identifier.</param>
        /// <returns>The assignment, or null when it is not found.</returns>
        Task<CongregationAssignmentDetailResult?> GetByIdAsync(CongregationType type, int id);

        /// <summary>
        /// Reads the targets, the roles and (kind 6) the countries of one kind for the assignment dialog.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, the kind and the search text.</param>
        /// <returns>The options.</returns>
        Task<CongregationAssignmentOptionsResult> GetTargetOptionsAsync(CongregationType type, CongregationAssignmentTargetQueryDTO query);

        /// <summary>
        /// Reads the active job roles of one institution of the diocese for the Job Role select of the assignment dialog (kind 2 Institution, IN32).
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence and the institution.</param>
        /// <returns>The job roles.</returns>
        Task<IReadOnlyList<CongregationLookupOptionResult>> GetJobRoleOptionsAsync(CongregationType type, CongregationAssignmentJobRoleQueryDTO query);

        /// <summary>
        /// Adds an assignment to a member.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The member and the assignment fields.</param>
        /// <returns>The new identifier, or a refusal code (CongregationAssignmentOutcome).</returns>
        Task<int> AddAsync(CongregationType type, CongregationAssignmentDTO input);

        /// <summary>
        /// Updates an assignment.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The assignment and its fields.</param>
        /// <returns>1 updated, or a refusal code.</returns>
        Task<int> UpdateAsync(CongregationType type, CongregationAssignmentUpdateDTO input);

        /// <summary>
        /// Ends an assignment.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The assignment and its end date.</param>
        /// <returns>1 ended, or a refusal code.</returns>
        Task<int> EndAsync(CongregationType type, CongregationAssignmentEndDTO input);

        /// <summary>
        /// Deletes (soft delete) an assignment.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The assignment identifier.</param>
        /// <returns>1 deleted, 0 not found.</returns>
        Task<int> DeleteAsync(CongregationType type, int id);
    }
}
