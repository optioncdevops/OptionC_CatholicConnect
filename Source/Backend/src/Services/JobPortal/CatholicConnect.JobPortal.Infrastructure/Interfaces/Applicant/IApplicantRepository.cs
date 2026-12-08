namespace CatholicConnect.JobPortal.Infrastructure.Interfaces.Applicant
{
    /// <summary>
    /// Data access of the poster's side of the applications (JobPortal.usp_Applicant_Manage, scripts 719 and 724), phase JP5; always scoped to the posting unit of
    /// the signed-in account.
    /// </summary>
    public interface IApplicantRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the job and the count of each status (usp_Applicant_Manage ActionId 3).
        /// </summary>
        /// <param name="jobId">The job id.</param>
        /// <returns>The counts, or null when the job is not of the unit.</returns>
        Task<ApplicantCountsResult?> GetApplicantCountsAsync(int jobId);

        /// <summary>
        /// Reads one page of the applicants of a job with the total (usp_Applicant_Manage ActionId 5).
        /// </summary>
        /// <param name="query">The job, the filters, the search, the sort and the paging.</param>
        /// <returns>The Result (1, -1 job not of the unit, -2 not a Poster) and the page.</returns>
        Task<HiringPageResult<ApplicantRowResult>> GetApplicantsAsync(ApplicantQueryDTO query);

        /// <summary>
        /// Reads one applicant and marks it viewed (usp_Applicant_Manage ActionId 4).
        /// </summary>
        /// <param name="id">The application id.</param>
        /// <returns>The applicant, or null when it is not of the unit.</returns>
        Task<ApplicantResult?> GetApplicantAsync(int id);

        /// <summary>
        /// Reads the stored file of an applicant and marks it viewed (usp_Applicant_Manage ActionId 6).
        /// </summary>
        /// <param name="applicationId">The application id.</param>
        /// <param name="fileId">The file id.</param>
        /// <returns>The file row, or null when it is out of reach.</returns>
        Task<ApplicantFileResult?> GetApplicantFileAsync(int applicationId, int fileId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a standalone note (usp_Applicant_Manage ActionId 1).
        /// </summary>
        /// <param name="input">The application and the note.</param>
        /// <returns>The new note id, or a HiringStatus code.</returns>
        Task<HiringResult> AddApplicantNoteAsync(ApplicantNoteDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the status of an application (usp_Applicant_Manage ActionId 2).
        /// </summary>
        /// <param name="input">The application, the expected and the new status, the optional note.</param>
        /// <returns>1, or a HiringStatus code.</returns>
        Task<HiringResult> ChangeApplicantStatusAsync(ApplicantStatusDTO input);

        #endregion PUT Methods
    }
}
