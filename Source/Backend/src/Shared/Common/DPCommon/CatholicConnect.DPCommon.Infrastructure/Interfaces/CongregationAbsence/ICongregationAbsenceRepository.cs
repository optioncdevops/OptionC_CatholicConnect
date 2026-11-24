namespace CatholicConnect.DPCommon.Infrastructure.Interfaces.CongregationAbsence
{
    /// <summary>
    /// Data access of the absences of the members of a congregation present in a diocese (dbo.usp_CongregationAbsence_Manage, decision RC8). Every call is limited to the
    /// signed-in user's diocese and to the type of the calling menu; an absence or member of another diocese or type is not found.
    /// </summary>
    public interface ICongregationAbsenceRepository
    {
        /// <summary>
        /// Reads one page of the absences of a presence or of a member.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence or the member, paging, search, sort and the status filter.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CongregationAbsenceListResult>> GetListAsync(CongregationType type, CongregationAbsenceQueryDTO query);

        /// <summary>
        /// Reads one absence.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The absence identifier.</param>
        /// <returns>The absence, or null when it is not found.</returns>
        Task<CongregationAbsenceDetailResult?> GetByIdAsync(CongregationType type, int id);

        /// <summary>
        /// Reads the purposes, the countries and the diocese's country for the absence dialog.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <returns>The options.</returns>
        Task<CongregationAbsenceOptionsResult> GetOptionsAsync(CongregationType type);

        /// <summary>
        /// Adds an absence to a member.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The member and the absence fields.</param>
        /// <returns>The new identifier, or a refusal code (CongregationAbsenceOutcome).</returns>
        Task<int> AddAsync(CongregationType type, CongregationAbsenceDTO input);

        /// <summary>
        /// Updates an absence.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The absence and its fields.</param>
        /// <returns>1 updated, or a refusal code.</returns>
        Task<int> UpdateAsync(CongregationType type, CongregationAbsenceUpdateDTO input);

        /// <summary>
        /// Records the return of an absence.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The absence and its return date.</param>
        /// <returns>1 recorded, or a refusal code.</returns>
        Task<int> RecordReturnAsync(CongregationType type, CongregationAbsenceReturnDTO input);

        /// <summary>
        /// Deletes (soft delete) an absence.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The absence identifier.</param>
        /// <returns>1 deleted, 0 not found.</returns>
        Task<int> DeleteAsync(CongregationType type, int id);
    }
}
