namespace CatholicConnect.Institution.Infrastructure.Interfaces.StaffRecognition
{
    /// <summary>
    /// Data access of the Role History and Recognition tabs of Staff Details (Institutions phase IN5): Institution.usp_StaffRecognition_Manage (script 746). The institution
    /// and the user come from UserContextData.
    /// </summary>
    public interface IStaffRecognitionRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the service record of the person of a staff row: years of service, role history, milestone suggestions (ActionId 6).
        /// </summary>
        /// <param name="staffId">Any live staff row of the person.</param>
        /// <returns>The service record, or null when the staff row is not found.</returns>
        Task<StaffServiceRecordResult?> GetServiceRecordAsync(int staffId);

        /// <summary>
        /// Reads one page of a person's recognitions (ActionId 5).
        /// </summary>
        /// <param name="query">The person's staff row, paging, search and sort.</param>
        /// <returns>The page with the total count.</returns>
        Task<PagedResult<StaffRecognitionResult>> GetListAsync(StaffRecognitionQueryDTO query);

        /// <summary>
        /// Reads one recognition with its note (ActionId 4).
        /// </summary>
        /// <param name="id">The award identifier.</param>
        /// <returns>The award, or null.</returns>
        Task<StaffRecognitionDetailResult?> GetByIdAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts a recognition (ActionId 1).
        /// </summary>
        /// <param name="input">The staff row and the fields.</param>
        /// <returns>The new identifier, or a StaffTrackingOutcome refusal (0 or less).</returns>
        Task<int> AddAsync(StaffRecognitionDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a recognition (ActionId 2).
        /// </summary>
        /// <param name="input">The award and the fields.</param>
        /// <returns>The StaffTrackingOutcome.</returns>
        Task<int> UpdateAsync(StaffRecognitionUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) a recognition (ActionId 3).
        /// </summary>
        /// <param name="id">The award identifier.</param>
        /// <returns>The StaffTrackingOutcome.</returns>
        Task<int> DeleteAsync(int id);

        #endregion DELETE Methods
    }
}
