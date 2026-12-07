namespace CatholicConnect.Institution.Infrastructure.Interfaces.StaffCredential
{
    /// <summary>
    /// Data access of the Licences And Certifications and Catechist Certification tabs of Staff Details (Institutions phase IN5): Institution.usp_StaffCredential_Manage
    /// (script 744). The institution and the user come from UserContextData.
    /// </summary>
    public interface IStaffCredentialRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of a person's licences and certifications (ActionId 5).
        /// </summary>
        /// <param name="query">The person's staff row, the kind, paging, search and sort.</param>
        /// <returns>The page with the total count.</returns>
        Task<PagedResult<StaffCredentialResult>> GetListAsync(StaffCredentialQueryDTO query);

        /// <summary>
        /// Reads one record with its notes (ActionId 4).
        /// </summary>
        /// <param name="id">The record identifier.</param>
        /// <returns>The record, or null.</returns>
        Task<StaffCredentialDetailResult?> GetByIdAsync(int id);

        /// <summary>
        /// Reads the active types of a kind and Other, or every active type (ActionId 7).
        /// </summary>
        /// <param name="credentialKind">The kind, or null.</param>
        /// <returns>The types.</returns>
        Task<List<CredentialTypeResult>> GetTypesAsync(byte? credentialKind);

        /// <summary>
        /// Reads the stored copy of a record (ActionId 6).
        /// </summary>
        /// <param name="id">The record identifier.</param>
        /// <returns>The stored copy, or null.</returns>
        Task<StaffTrackingFileResult?> GetFileAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts a record (ActionId 1).
        /// </summary>
        /// <param name="record">The staff row, the kind, the fields and the stored copy.</param>
        /// <returns>The new identifier, or a StaffTrackingOutcome refusal (0 or less).</returns>
        Task<int> AddAsync(StaffCredentialRecordDTO record);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a record (ActionId 2).
        /// </summary>
        /// <param name="record">The record, the fields, a new copy or RemoveFile.</param>
        /// <returns>The outcome and the replaced or removed copy.</returns>
        Task<StaffTrackingWriteResult> UpdateAsync(StaffCredentialRecordDTO record);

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
