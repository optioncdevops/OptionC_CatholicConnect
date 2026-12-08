namespace CatholicConnect.JobPortal.Application.Contracts.JobSearch
{
    /// <summary>
    /// Business contract of Find Jobs, the job page and the employer page (phase JP4, D4-1 to D4-4): every job read is limited to the jobs the signed-in Job Seeker
    /// may see, and a job or employer out of reach answers 404.
    /// </summary>
    public interface IJobSearchService
    {
        #region GET Methods

        /// <summary>
        /// Returns the filter choices of Find Jobs.
        /// </summary>
        /// <returns>ResultArgs with a JobFiltersResult.</returns>
        Task<ResultArgs> GetJobFiltersAsync();

        /// <summary>
        /// Returns one page of Find Jobs.
        /// </summary>
        /// <param name="query">The search, the filters, the paging and the sort.</param>
        /// <returns>ResultArgs with a PagedResult of JobCardResult.</returns>
        Task<ResultArgs> FindJobsAsync(FindJobsQueryDTO query);

        /// <summary>
        /// Returns the job page of a visible job and records Recently Viewed.
        /// </summary>
        /// <param name="id">The job id.</param>
        /// <returns>ResultArgs with a JobDetailResult, or NotFound.</returns>
        Task<ResultArgs> GetJobDetailAsync(int id);

        /// <summary>
        /// Returns the cover photo of a visible job.
        /// </summary>
        /// <param name="id">The job id.</param>
        /// <returns>ResultArgs with a FileDownloadResult, or NotFound.</returns>
        Task<ResultArgs> GetJobCoverAsync(int id);

        /// <summary>
        /// Returns the job-description file of a visible job.
        /// </summary>
        /// <param name="id">The job id.</param>
        /// <returns>ResultArgs with a FileDownloadResult, or NotFound.</returns>
        Task<ResultArgs> GetJobDescriptionFileAsync(int id);

        /// <summary>
        /// Returns an employer that has a job the seeker may see.
        /// </summary>
        /// <param name="key">The posting unit.</param>
        /// <returns>ResultArgs with an EmployerProfileResult, or NotFound.</returns>
        Task<ResultArgs> GetEmployerAsync(EmployerKeyDTO key);

        /// <summary>
        /// Returns one page of the jobs of an employer the seeker may see.
        /// </summary>
        /// <param name="query">The posting unit and the paging.</param>
        /// <returns>ResultArgs with a PagedResult of JobCardResult.</returns>
        Task<ResultArgs> GetEmployerJobsAsync(EmployerJobsQueryDTO query);

        /// <summary>
        /// Returns the logo of an employer that has a job the seeker may see.
        /// </summary>
        /// <param name="key">The posting unit.</param>
        /// <returns>ResultArgs with a FileDownloadResult, or NotFound.</returns>
        Task<ResultArgs> GetEmployerLogoAsync(EmployerKeyDTO key);

        /// <summary>
        /// Returns one page of Jobs for You (phase JP6, D6-11): the visible jobs ranked from the seeker's skills, preferences and places, each with its reasons.
        /// </summary>
        /// <param name="query">The paging.</param>
        /// <returns>ResultArgs with a JobsForYouResult.</returns>
        Task<ResultArgs> GetJobsForYouAsync(SeekerPageQueryDTO query);

        #endregion GET Methods
    }
}
