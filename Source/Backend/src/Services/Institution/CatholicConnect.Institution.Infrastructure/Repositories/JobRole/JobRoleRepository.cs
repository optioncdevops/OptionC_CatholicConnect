namespace CatholicConnect.Institution.Infrastructure.Repositories.JobRole
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IJobRoleRepository for the Institution microservice (Job Roles, decision IN32, Institutions phase IN3).
    /// Infrastructure Responsibility:
    /// - Calls Institution.usp_JobRole_Manage through IDapperHandler; the institution and the user come from UserContextData (the token), never from the request.
    /// </summary>
    public class JobRoleRepository(IDapperHandler dapperHandler, UserContextData userContext): IJobRoleRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the institution's job roles.
        /// </summary>
        /// <remarks>
        /// Purpose: The Job Roles list (server-side paging, search, sort and status filter).
        /// Request Flow: JobRoleService.GetListAsync() -> JobRoleRepository.GetListAsync() -> SQL Server.
        /// Validation Details: JobRoleQueryDTOValidator ran before the action.
        /// Business Logic: UserContextData.InstitutionId scopes the list; the query is passed on as given.
        /// Repository Interaction: Runs StoredProcedure.JobRoleManage with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync (the page, then the count).
        /// Response Details: The page with the total count.
        /// </remarks>
        /// <param name="query">The paging, search, sort and status filter.</param>
        /// <returns>The page with the total count.</returns>
        public async Task<PagedResult<JobRoleResult>> GetListAsync(JobRoleQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.IsActive, query.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.JobRoleManage, parameters, async grid => new PagedResult<JobRoleResult> { Items = [.. await grid.ReadAsync<JobRoleResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one job role of the institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Job Role dialog.
        /// Request Flow: JobRoleService.GetByIdAsync() -> JobRoleRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A role of another institution is not found.
        /// Repository Interaction: Runs StoredProcedure.JobRoleManage with ActionId DefaultNumber.Four through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The role, or null.
        /// </remarks>
        /// <param name="id">The role identifier.</param>
        /// <returns>The role, or null when it is not one of the institution's live roles.</returns>
        public async Task<JobRoleResult?> GetByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<JobRoleResult>(StoredProcedure.JobRoleManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the institution's active job roles for the staff form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Job Role select of the staff form (IN32: active roles only).
        /// Request Flow: JobRoleService.GetOptionsAsync() -> JobRoleRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A bounded list returned whole.
        /// Repository Interaction: Runs StoredProcedure.JobRoleManage with ActionId DefaultNumber.Six through IDapperHandler.QueryAsync.
        /// Response Details: The active roles.
        /// </remarks>
        /// <returns>The active roles, display order.</returns>
        public async Task<List<JobRoleOptionResult>> GetOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            return [.. await dapperHandler.QueryAsync<JobRoleOptionResult>(StoredProcedure.JobRoleManage, parameters, CommandType.StoredProcedure)];
        }

        /// <summary>
        /// Reads the active job role categories.
        /// </summary>
        /// <remarks>
        /// Purpose: The Category select of the job role dialog.
        /// Request Flow: JobRoleService.GetCategoriesAsync() -> JobRoleRepository.GetCategoriesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The fixed shared list dbo.InstitutionRoleCategory.
        /// Repository Interaction: Runs StoredProcedure.JobRoleManage with ActionId DefaultNumber.Seven through IDapperHandler.QueryAsync.
        /// Response Details: The categories.
        /// </remarks>
        /// <returns>The categories.</returns>
        public async Task<List<JobRoleCategoryResult>> GetCategoriesAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            return [.. await dapperHandler.QueryAsync<JobRoleCategoryResult>(StoredProcedure.JobRoleManage, parameters, CommandType.StoredProcedure)];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a job role to the institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Job Role dialog.
        /// Request Flow: JobRoleService.AddAsync() -> JobRoleRepository.AddAsync() -> SQL Server.
        /// Validation Details: JobRoleBaseDTOValidator ran before the action.
        /// Business Logic: The institution and CreatedBy come from UserContextData; a new role has no system code.
        /// Repository Interaction: Runs StoredProcedure.JobRoleManage with ActionId DefaultNumber.One through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new identifier, or a refusal (0, -2, -3).
        /// </remarks>
        /// <param name="input">The role fields.</param>
        /// <returns>The new identifier, or a JobRoleOutcome refusal (0 or less).</returns>
        public async Task<int> AddAsync(JobRoleBaseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.JobRole.Name, input.Name, DbType.String, size: JobRoleLimits.NameMaxLength);
            parameters.Add(Params.JobRole.RoleCategoryId, input.RoleCategoryId, DbType.Int32);
            parameters.Add(Params.JobRole.DisplayOrder, input.DisplayOrder, DbType.Int32);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.JobRoleManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a job role of the institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Job Role dialog.
        /// Request Flow: JobRoleService.UpdateAsync() -> JobRoleRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: JobRoleDTOValidator ran before the action.
        /// Business Logic: The system code is never sent (a rename keeps it); UpdatedBy comes from UserContextData.
        /// Repository Interaction: Runs StoredProcedure.JobRoleManage with ActionId DefaultNumber.Two through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a refusal (0, -2, -3).
        /// </remarks>
        /// <param name="input">The role and its fields.</param>
        /// <returns>The JobRoleOutcome.</returns>
        public async Task<int> UpdateAsync(JobRoleDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.JobRole.Name, input.Name, DbType.String, size: JobRoleLimits.NameMaxLength);
            parameters.Add(Params.JobRole.RoleCategoryId, input.RoleCategoryId, DbType.Int32);
            parameters.Add(Params.JobRole.DisplayOrder, input.DisplayOrder, DbType.Int32);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.JobRoleManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) a job role of the institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Job Roles list.
        /// Request Flow: JobRoleService.DeleteAsync() -> JobRoleRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Refused (-7) while a current staff row or an open congregation assignment holds the role.
        /// Repository Interaction: Runs StoredProcedure.JobRoleManage with ActionId DefaultNumber.Three through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a refusal (0, -7).
        /// </remarks>
        /// <param name="id">The role identifier.</param>
        /// <returns>The JobRoleOutcome.</returns>
        public async Task<int> DeleteAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.JobRoleManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods
    }
}
