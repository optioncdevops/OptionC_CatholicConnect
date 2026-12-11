namespace CatholicConnect.Institution.Application.Contracts.StaffCredential
{
    /// <summary>
    /// Business logic of the Licences And Certifications and Catechist Certification tabs of Staff Details (Institutions phase IN5, feature 12).
    /// </summary>
    public interface IStaffCredentialService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of a person's licences and certifications.
        /// </summary>
        /// <param name="query">The person's staff row, the kind, paging, search and sort.</param>
        /// <returns>ResultArgs containing a PagedResult of StaffCredentialResult.</returns>
        Task<ResultArgs> GetListAsync(StaffCredentialQueryDTO query);

        /// <summary>
        /// Returns one licence or certification with its notes.
        /// </summary>
        /// <param name="id">The record identifier.</param>
        /// <returns>ResultArgs containing a StaffCredentialDetailResult.</returns>
        Task<ResultArgs> GetByIdAsync(int id);

        /// <summary>
        /// Returns the active credential types of a kind and Other, or every active type.
        /// </summary>
        /// <param name="credentialKind">The kind, or null.</param>
        /// <returns>ResultArgs containing a list of CredentialTypeResult.</returns>
        Task<ResultArgs> GetTypesAsync(byte? credentialKind);

        /// <summary>
        /// Returns the copy of a record.
        /// </summary>
        /// <param name="id">The record identifier.</param>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        Task<ResultArgs> GetFileAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a licence or certification with an optional copy.
        /// </summary>
        /// <param name="input">The staff row, the kind, the fields and the copy.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddAsync(StaffCredentialDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a licence or certification; a new copy replaces the old one.
        /// </summary>
        /// <param name="input">The record, the fields, a new copy or RemoveFile.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(StaffCredentialUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a licence or certification and its copy.
        /// </summary>
        /// <param name="id">The record identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(int id);

        #endregion DELETE Methods
    }
}
