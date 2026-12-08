namespace CatholicConnect.JobPortal.Infrastructure.Interfaces.JobSearch
{
    /// <summary>
    /// Data access of Find Jobs, the job page and the employer page (phase JP4): JobPortal.usp_JobSearch_Manage (scripts 709, 713 to 715), always for the
    /// signed-in account and only for the jobs it may see (JobPortal.fn_VisibleJob).
    /// </summary>
    public interface IJobSearchRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the filter choices of Find Jobs (ActionId 1).
        /// </summary>
        /// <returns>The categories, employment types, workplace types and the dioceses with a visible job.</returns>
        Task<JobFiltersResult> GetJobFiltersAsync();

        /// <summary>
        /// Reads one page of Find Jobs with the total count (ActionId 2).
        /// </summary>
        /// <param name="query">The search, the filters, the paging and the sort.</param>
        /// <returns>The page of job cards.</returns>
        Task<PagedResult<JobCardResult>> FindJobsAsync(FindJobsQueryDTO query);

        /// <summary>
        /// Reads the job page of a visible job and records Recently Viewed (ActionId 3).
        /// </summary>
        /// <param name="id">The job id.</param>
        /// <returns>The job page, or null when the job is out of reach.</returns>
        Task<JobDetailResult?> GetJobDetailAsync(int id);

        /// <summary>
        /// Reads an employer that has a job the seeker may see (ActionId 4).
        /// </summary>
        /// <param name="key">The posting unit.</param>
        /// <returns>The employer, or null.</returns>
        Task<EmployerProfileResult?> GetEmployerAsync(EmployerKeyDTO key);

        /// <summary>
        /// Reads one page of the jobs of an employer the seeker may see, newest first, with the total count (ActionId 5).
        /// </summary>
        /// <param name="query">The posting unit and the paging.</param>
        /// <returns>The page of job cards.</returns>
        Task<PagedResult<JobCardResult>> GetEmployerJobsAsync(EmployerJobsQueryDTO query);

        /// <summary>
        /// Reads the stored files of a visible job (ActionId 6).
        /// </summary>
        /// <param name="id">The job id.</param>
        /// <returns>The stored names, or null when the job is out of reach.</returns>
        Task<JobFilesResult?> GetJobFilesAsync(int id);

        /// <summary>
        /// Reads the stored logo of an employer that has a job the seeker may see (ActionId 7).
        /// </summary>
        /// <param name="key">The posting unit.</param>
        /// <returns>The stored name (null when there is no logo), or null when the employer is out of reach.</returns>
        Task<EmployerLogoResult?> GetEmployerLogoAsync(EmployerKeyDTO key);

        /// <summary>
        /// Reads one page of Jobs for You (phase JP6, D6-11; JobPortal.usp_JobForYou_Manage 1): the visible jobs ranked from the seeker's skills, preferences and
        /// places, each with its reasons, and whether the seeker has any signal.
        /// </summary>
        /// <param name="query">The paging.</param>
        /// <returns>HasSignals and the page in ranking order.</returns>
        Task<JobsForYouResult> GetJobsForYouAsync(SeekerPageQueryDTO query);

        #endregion GET Methods
    }
}
