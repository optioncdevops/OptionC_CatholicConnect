namespace CatholicConnect.Institution.Application.Contracts.JobRole
{
    /// <summary>
    /// Service contract of the Job Roles page of the Institution microservice (decision IN32, Institutions phase IN3).
    /// Acts as the business-logic layer between JobRoleController and IJobRoleRepository.
    /// Responsibility:
    /// - Lists, reads, adds, changes and deletes the job roles of the token's institution, and gives the staff form its active roles; owns every ResultArgs.
    /// </summary>
    public interface IJobRoleService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the institution's job roles.
        /// </summary>
        /// <param name="query">The paging, search, sort and status filter.</param>
        /// <returns>ResultArgs containing a PagedResult of JobRoleResult.</returns>
        Task<ResultArgs> GetListAsync(JobRoleQueryDTO query);

        /// <summary>
        /// Returns one job role of the institution.
        /// </summary>
        /// <param name="id">The role identifier.</param>
        /// <returns>ResultArgs containing a JobRoleResult.</returns>
        Task<ResultArgs> GetByIdAsync(int id);

        /// <summary>
        /// Returns the institution's active job roles for the staff form.
        /// </summary>
        /// <returns>ResultArgs containing a list of JobRoleOptionResult.</returns>
        Task<ResultArgs> GetOptionsAsync();

        /// <summary>
        /// Returns the active job role categories.
        /// </summary>
        /// <returns>ResultArgs containing a list of JobRoleCategoryResult.</returns>
        Task<ResultArgs> GetCategoriesAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a job role to the institution.
        /// </summary>
        /// <param name="input">The role fields.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddAsync(JobRoleBaseDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a job role of the institution.
        /// </summary>
        /// <param name="input">The role and its fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(JobRoleDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a job role of the institution that no current staff row holds.
        /// </summary>
        /// <param name="id">The role identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(int id);

        #endregion DELETE Methods
    }
}
