namespace CatholicConnect.Institution.Infrastructure.Interfaces.SafeEnvironment
{
    /// <summary>
    /// Data access of the Safe Environment tab of Staff Details (Institutions phase IN5): Institution.usp_SafeEnvironment_Manage (script 841). The institution and the user come
    /// from UserContextData.
    /// </summary>
    public interface ISafeEnvironmentRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the safe-environment record and status of the person of a staff row (ActionId 4).
        /// </summary>
        /// <param name="staffId">Any live staff row of the person in the token's institution.</param>
        /// <returns>The record and status (Id null when the person has no record), or null when the staff row is not found.</returns>
        Task<SafeEnvironmentResult?> GetAsync(int staffId);

        /// <summary>
        /// Reads the stored copy of a record (ActionId 5).
        /// </summary>
        /// <param name="id">The record identifier.</param>
        /// <returns>The stored copy, or null.</returns>
        Task<StaffTrackingFileResult?> GetFileAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts the record of a person (ActionId 1).
        /// </summary>
        /// <param name="record">The staff row, the fields and the stored copy.</param>
        /// <returns>The new identifier, or a StaffTrackingOutcome refusal (0 or less).</returns>
        Task<int> AddAsync(SafeEnvironmentRecordDTO record);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a record (ActionId 2).
        /// </summary>
        /// <param name="record">The record, the fields, a new copy or RemoveFile.</param>
        /// <returns>The outcome and the replaced or removed copy.</returns>
        Task<StaffTrackingWriteResult> UpdateAsync(SafeEnvironmentRecordDTO record);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) a record (ActionId 3).
        /// </summary>
        /// <param name="id">The record identifier.</param>
        /// <returns>The outcome and the copy to remove.</returns>
        Task<StaffTrackingWriteResult> DeleteAsync(int id);

        #endregion DELETE Methods
    }
}
