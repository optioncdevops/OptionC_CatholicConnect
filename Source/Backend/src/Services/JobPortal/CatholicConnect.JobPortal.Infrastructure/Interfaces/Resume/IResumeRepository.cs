namespace CatholicConnect.JobPortal.Infrastructure.Interfaces.Resume
{
    /// <summary>
    /// Data access of My Résumés (phase JP3): JobPortal.usp_Resume_Manage (script 705), always for the signed-in account; a résumé of another account is not found.
    /// </summary>
    public interface IResumeRepository
    {
        #region GET Methods

        /// <summary>
        /// Lists the résumés of the signed-in account (ActionId 5).
        /// </summary>
        /// <returns>The résumés, the default first, then the newest (empty for an account that is not a current Job Seeker).</returns>
        Task<List<ResumeResult>> GetResumesAsync();

        /// <summary>
        /// Reads one résumé of the signed-in account for the download (ActionId 4).
        /// </summary>
        /// <param name="id">The résumé id.</param>
        /// <returns>The résumé with its stored name, or null when it is not the account's.</returns>
        Task<ResumeFileResult?> GetResumeFileAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records a stored résumé file (ActionId 1); the count of 5 is checked under a lock.
        /// </summary>
        /// <param name="input">The display name, the stored name, the type and the size.</param>
        /// <returns>The new id, or a SeekerStatus code.</returns>
        Task<SeekerResult> InsertResumeAsync(ResumeRecordDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a résumé of the signed-in account (ActionId 2).
        /// </summary>
        /// <param name="input">The résumé id and its new name.</param>
        /// <returns>The outcome (SeekerStatus).</returns>
        Task<SeekerResult> RenameResumeAsync(ResumeRenameDTO input);

        /// <summary>
        /// Makes a résumé of the signed-in account the default (ActionId 6).
        /// </summary>
        /// <param name="id">The résumé id.</param>
        /// <returns>The outcome (SeekerStatus).</returns>
        Task<SeekerResult> SetDefaultResumeAsync(int id);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a résumé of the signed-in account (ActionId 3); the newest remaining becomes the default when the default goes.
        /// </summary>
        /// <param name="id">The résumé id.</param>
        /// <returns>The outcome with the stored file name to remove, or a SeekerStatus code.</returns>
        Task<SeekerResult> DeleteResumeAsync(int id);

        #endregion DELETE Methods
    }
}
