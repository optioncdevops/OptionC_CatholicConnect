namespace CatholicConnect.Institution.Application.Contracts.StaffRecognition
{
    /// <summary>
    /// Business logic of the Role History and Recognition tabs of Staff Details (Institutions phase IN5, feature 3 Staff).
    /// </summary>
    public interface IStaffRecognitionService
    {
        #region GET Methods

        /// <summary>
        /// Returns the role history, the years of service and the milestone suggestions of the person of a staff row.
        /// </summary>
        /// <param name="staffId">Any live staff row of the person.</param>
        /// <returns>ResultArgs containing a StaffServiceRecordResult.</returns>
        Task<ResultArgs> GetServiceRecordAsync(int staffId);

        /// <summary>
        /// Returns one page of a person's recognitions.
        /// </summary>
        /// <param name="query">The person's staff row, paging, search and sort.</param>
        /// <returns>ResultArgs containing a PagedResult of StaffRecognitionResult.</returns>
        Task<ResultArgs> GetListAsync(StaffRecognitionQueryDTO query);

        /// <summary>
        /// Returns one recognition with its note.
        /// </summary>
        /// <param name="id">The award identifier.</param>
        /// <returns>ResultArgs containing a StaffRecognitionDetailResult.</returns>
        Task<ResultArgs> GetByIdAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a recognition, or confirms a suggested milestone.
        /// </summary>
        /// <param name="input">The staff row and the fields.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddAsync(StaffRecognitionDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a recognition.
        /// </summary>
        /// <param name="input">The award and the fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(StaffRecognitionUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a recognition.
        /// </summary>
        /// <param name="id">The award identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(int id);

        #endregion DELETE Methods
    }
}
