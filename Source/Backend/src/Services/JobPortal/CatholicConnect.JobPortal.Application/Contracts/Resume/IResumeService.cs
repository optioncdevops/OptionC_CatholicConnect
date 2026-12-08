namespace CatholicConnect.JobPortal.Application.Contracts.Resume
{
    /// <summary>
    /// Business contract of My Résumés (phase JP3, D3-7): up to 5 files of the signed-in Job Seeker, one default, served only to the owner.
    /// </summary>
    public interface IResumeService
    {
        #region GET Methods

        /// <summary>
        /// Returns the résumés of the signed-in account.
        /// </summary>
        /// <returns>ResultArgs with the list of ResumeResult.</returns>
        Task<ResultArgs> GetResumesAsync();

        /// <summary>
        /// Returns the file of one résumé of the signed-in account.
        /// </summary>
        /// <param name="id">The résumé id.</param>
        /// <returns>ResultArgs with a FileDownloadResult, or NotFound.</returns>
        Task<ResultArgs> GetResumeFileAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores and records an uploaded résumé.
        /// </summary>
        /// <param name="input">The file and the optional display name.</param>
        /// <returns>ResultArgs with the new id, or the refusal (413, 415, 409, 422, 403).</returns>
        Task<ResultArgs> UploadResumeAsync(ResumeUploadDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a résumé of the signed-in account.
        /// </summary>
        /// <param name="input">The résumé id and its new name.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        Task<ResultArgs> RenameResumeAsync(ResumeRenameDTO input);

        /// <summary>
        /// Makes a résumé of the signed-in account the default.
        /// </summary>
        /// <param name="id">The résumé id.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        Task<ResultArgs> SetDefaultResumeAsync(int id);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a résumé of the signed-in account and its file.
        /// </summary>
        /// <param name="id">The résumé id.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        Task<ResultArgs> DeleteResumeAsync(int id);

        #endregion DELETE Methods
    }
}
