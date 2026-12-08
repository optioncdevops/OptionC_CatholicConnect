namespace CatholicConnect.Institution.Infrastructure.Interfaces.JobRole
{
    /// <summary>
    /// Repository interface of the Job Roles page of the Institution microservice (decision IN32, Institutions phase IN3).
    /// Repository Responsibility:
    /// - Calls Institution.usp_JobRole_Manage; the institution and the user come from UserContextData (the token), never from the request.
    /// </summary>
    public interface IJobRoleRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the institution's job roles.
        /// </summary>
        /// <param name="query">The paging, search, sort and status filter.</param>
        /// <returns>The page with the total count.</returns>
        Task<PagedResult<JobRoleResult>> GetListAsync(JobRoleQueryDTO query);

        /// <summary>
        /// Reads one job role of the institution.
        /// </summary>
        /// <param name="id">The role identifier.</param>
        /// <returns>The role, or null when it is not one of the institution's live roles.</returns>
        Task<JobRoleResult?> GetByIdAsync(int id);

        /// <summary>
        /// Reads the institution's active job roles for the staff form.
        /// </summary>
        /// <returns>The active roles, display order.</returns>
        Task<List<JobRoleOptionResult>> GetOptionsAsync();

        /// <summary>
        /// Reads the active job role categories.
        /// </summary>
        /// <returns>The categories.</returns>
        Task<List<JobRoleCategoryResult>> GetCategoriesAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a job role to the institution.
        /// </summary>
        /// <param name="input">The role fields.</param>
        /// <returns>The new identifier, or a JobRoleOutcome refusal (0 or less).</returns>
        Task<int> AddAsync(JobRoleBaseDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a job role of the institution.
        /// </summary>
        /// <param name="input">The role and its fields.</param>
        /// <returns>The JobRoleOutcome.</returns>
        Task<int> UpdateAsync(JobRoleDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) a job role of the institution.
        /// </summary>
        /// <param name="id">The role identifier.</param>
        /// <returns>The JobRoleOutcome.</returns>
        Task<int> DeleteAsync(int id);

        #endregion DELETE Methods
    }
}
