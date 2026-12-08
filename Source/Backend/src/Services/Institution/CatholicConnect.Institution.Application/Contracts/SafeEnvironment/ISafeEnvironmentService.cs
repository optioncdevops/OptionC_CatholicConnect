namespace CatholicConnect.Institution.Application.Contracts.SafeEnvironment
{
    /// <summary>
    /// Business logic of the Safe Environment tab of Staff Details (Institutions phase IN5, feature 11): the record and status of a person, its copy, add, update, delete.
    /// </summary>
    public interface ISafeEnvironmentService
    {
        #region GET Methods

        /// <summary>
        /// Returns the safe-environment record and status of the person of a staff row.
        /// </summary>
        /// <param name="staffId">Any live staff row of the person in the token's institution.</param>
        /// <returns>ResultArgs containing a SafeEnvironmentResult.</returns>
        Task<ResultArgs> GetAsync(int staffId);

        /// <summary>
        /// Returns the copy of a record.
        /// </summary>
        /// <param name="id">The record identifier.</param>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        Task<ResultArgs> GetFileAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds the record of a person with an optional copy.
        /// </summary>
        /// <param name="input">The staff row, the fields and the copy.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddAsync(SafeEnvironmentDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a record; a new copy replaces the old one.
        /// </summary>
        /// <param name="input">The record, the fields, a new copy or RemoveFile.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(SafeEnvironmentUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a record and its copy.
        /// </summary>
        /// <param name="id">The record identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(int id);

        #endregion DELETE Methods
    }
}
