namespace CatholicConnect.JobPortal.Infrastructure.Interfaces.Application
{
    /// <summary>
    /// Data access of Easy Apply, My Applications (JobPortal.usp_Application_Manage, script 711) and Apply on the employer's website
    /// (JobPortal.usp_ExternalApply_Manage, script 712), phase JP4; always for the signed-in account.
    /// </summary>
    public interface IApplicationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the apply form of a visible job with apply method 1 (usp_Application_Manage ActionId 3).
        /// </summary>
        /// <param name="jobId">The job id.</param>
        /// <returns>The form, or null when the job is out of reach.</returns>
        Task<ApplyFormResult?> GetApplyFormAsync(int jobId);

        /// <summary>
        /// Reads one page of My Applications, newest first, with the total count (usp_Application_Manage ActionId 5).
        /// </summary>
        /// <param name="query">The status filter and the paging.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<MyApplicationRowResult>> GetMyApplicationsAsync(MyApplicationsQueryDTO query);

        /// <summary>
        /// Reads one application of the seeker (usp_Application_Manage ActionId 4).
        /// </summary>
        /// <param name="id">The application id.</param>
        /// <returns>The application, or null when it is not the seeker's.</returns>
        Task<MyApplicationResult?> GetMyApplicationAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records an application with its answers and the files the service stored (usp_Application_Manage ActionId 1).
        /// </summary>
        /// <param name="input">The job, the cover letter, the answers and the stored files.</param>
        /// <returns>The new id or a SeekerJobStatus code, and whether the résumé copy was recorded.</returns>
        Task<ApplyOutcomeResult> ApplyAsync(ApplicationRecordDTO input);

        /// <summary>
        /// Records a click on the employer's link of a visible job with apply method 2 and reads the link (usp_ExternalApply_Manage ActionId 1).
        /// </summary>
        /// <param name="jobId">The job id.</param>
        /// <returns>1 with the link, or a SeekerJobStatus code.</returns>
        Task<ExternalApplyResult> OpenExternalLinkAsync(int jobId);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Sets or clears "I applied" on a job whose link the seeker opened (usp_ExternalApply_Manage ActionId 2).
        /// </summary>
        /// <param name="input">The job and the mark.</param>
        /// <returns>1, or a SeekerJobStatus code.</returns>
        Task<ExternalApplyResult> MarkExternalAppliedAsync(MarkExternalAppliedDTO input);

        /// <summary>
        /// Withdraws an application of the seeker while it is Applied or Shortlisted (usp_Application_Manage ActionId 2).
        /// </summary>
        /// <param name="id">The application id.</param>
        /// <returns>1, or a SeekerJobStatus code.</returns>
        Task<SeekerResult> WithdrawApplicationAsync(int id);

        #endregion PUT Methods
    }
}
