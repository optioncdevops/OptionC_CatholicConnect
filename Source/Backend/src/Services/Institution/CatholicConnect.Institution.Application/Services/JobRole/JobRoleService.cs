namespace CatholicConnect.Institution.Application.Services.JobRole
{
    /// <summary>
    /// Business-logic implementation of IJobRoleService for the Institution microservice (Job Roles, decision IN32, Institutions phase IN3).
    /// Service Responsibility:
    /// - Calls IJobRoleRepository with the token's institution (the repository reads it from UserContextData), maps the procedure outcomes to catalog messages and owns every ResultArgs.
    /// </summary>
    public class JobRoleService(IJobRoleRepository repository, UserContextData userContext, ILogger<JobRoleService> logger): IJobRoleService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the institution's job roles.
        /// </summary>
        /// <remarks>
        /// Purpose: The Job Roles list.
        /// Request Flow: JobRoleController.GetJobRoles() -> JobRoleService.GetListAsync() -> IJobRoleRepository.GetListAsync().
        /// Validation Details: JobRoleQueryDTOValidator ran before the action; the token must carry an account and an institution.
        /// Business Logic: The query is passed on as given (paging limits are the validator's).
        /// Repository Interaction: Calls IJobRoleRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and status filter.</param>
        /// <returns>ResultArgs containing a PagedResult of JobRoleResult.</returns>
        public async Task<ResultArgs> GetListAsync(JobRoleQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobRoleLogMessages.GetJobRolesFailed, userContext.InstitutionId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one job role of the institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Job Role dialog.
        /// Request Flow: JobRoleController.GetJobRoleById() -> JobRoleService.GetByIdAsync() -> IJobRoleRepository.GetByIdAsync().
        /// Validation Details: The token must carry an account and an institution.
        /// Business Logic: A role of another institution answers NotFound.
        /// Repository Interaction: Calls IJobRoleRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the role; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The role identifier.</param>
        /// <returns>ResultArgs containing a JobRoleResult.</returns>
        public async Task<ResultArgs> GetByIdAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var role = await repository.GetByIdAsync(id);
                    result.StatusCode = role is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = role is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = role;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobRoleLogMessages.GetJobRolesFailed, userContext.InstitutionId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the institution's active job roles for the staff form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Job Role select of the staff form (IN32: only active roles are offered).
        /// Request Flow: JobRoleController.GetJobRoleOptions() -> JobRoleService.GetOptionsAsync() -> IJobRoleRepository.GetOptionsAsync().
        /// Validation Details: The token must carry an account and an institution; FeatureAccessFilter checked the Staff right.
        /// Business Logic: A bounded list returned whole, display order.
        /// Repository Interaction: Calls IJobRoleRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the roles; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing a list of JobRoleOptionResult.</returns>
        public async Task<ResultArgs> GetOptionsAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobRoleLogMessages.GetJobRolesFailed, userContext.InstitutionId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the active job role categories.
        /// </summary>
        /// <remarks>
        /// Purpose: The Category select of the job role dialog.
        /// Request Flow: JobRoleController.GetJobRoleCategories() -> JobRoleService.GetCategoriesAsync() -> IJobRoleRepository.GetCategoriesAsync().
        /// Validation Details: The token must carry an account and an institution.
        /// Business Logic: The fixed shared list of IN32.
        /// Repository Interaction: Calls IJobRoleRepository.GetCategoriesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the categories; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing a list of JobRoleCategoryResult.</returns>
        public async Task<ResultArgs> GetCategoriesAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetCategoriesAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobRoleLogMessages.GetJobRolesFailed, userContext.InstitutionId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a job role to the institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Job Role dialog.
        /// Request Flow: JobRoleController.SaveJobRole() -> JobRoleService.AddAsync() -> IJobRoleRepository.AddAsync().
        /// Validation Details: JobRoleBaseDTOValidator ran before the action; FeatureAccessFilter checked Read/Write on Job Roles; the token must carry an account and an institution.
        /// Business Logic: The name is unique among the institution's live roles; the category must be active; a new role has no system code.
        /// Repository Interaction: Calls IJobRoleRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new identifier; UnAuthorized; NotFound; Conflict (name); UnprocessableEntity (category); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The role fields.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddAsync(JobRoleBaseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    int saved = await repository.AddAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (JobRoleOutcome)saved switch
                    {
                        JobRoleOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        JobRoleOutcome.NameExists => (ErrorCodes.Conflict, JobRoleMessages.NameExists),
                        JobRoleOutcome.CategoryInvalid => (ErrorCodes.UnprocessableEntity, JobRoleMessages.CategoryInvalid),
                        JobRoleOutcome.InUse => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        JobRoleOutcome.HeadRoleShared => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        JobRoleOutcome.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobRoleLogMessages.SaveJobRoleFailed, 0, userContext.InstitutionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a job role of the institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Job Role dialog (rename, category, display order, activate or deactivate).
        /// Request Flow: JobRoleController.UpdateJobRole() -> JobRoleService.UpdateAsync() -> IJobRoleRepository.UpdateAsync().
        /// Validation Details: JobRoleDTOValidator ran before the action; FeatureAccessFilter checked Read/Write on Job Roles; the token must carry an account and an institution.
        /// Business Logic: A seeded role keeps its system code when renamed; a role of another institution answers NotFound; deactivating a held role is allowed.
        /// Repository Interaction: Calls IJobRoleRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict (name); UnprocessableEntity (category); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The role and its fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(JobRoleDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    (result.StatusCode, result.StatusMessage) = (JobRoleOutcome)await repository.UpdateAsync(input) switch
                    {
                        JobRoleOutcome.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        JobRoleOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        JobRoleOutcome.NameExists => (ErrorCodes.Conflict, JobRoleMessages.NameExists),
                        JobRoleOutcome.CategoryInvalid => (ErrorCodes.UnprocessableEntity, JobRoleMessages.CategoryInvalid),
                        JobRoleOutcome.HeadRoleShared => (ErrorCodes.Conflict, JobRoleMessages.HeadRoleShared),
                        JobRoleOutcome.InUse => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobRoleLogMessages.SaveJobRoleFailed, input.Id, userContext.InstitutionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a job role of the institution that no current staff row holds.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Job Roles list.
        /// Request Flow: JobRoleController.DeleteJobRole() -> JobRoleService.DeleteAsync() -> IJobRoleRepository.DeleteAsync().
        /// Validation Details: FeatureAccessFilter checked Read/Write on Job Roles; the token must carry an account and an institution.
        /// Business Logic: IN32: a role held by a current staff row (or an open congregation assignment) is refused: deactivate it instead. Soft delete; history keeps the role.
        /// Repository Interaction: Calls IJobRoleRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict (in use); InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The role identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    (result.StatusCode, result.StatusMessage) = (JobRoleOutcome)await repository.DeleteAsync(id) switch
                    {
                        JobRoleOutcome.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        JobRoleOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        JobRoleOutcome.InUse => (ErrorCodes.Conflict, JobRoleMessages.InUse),
                        JobRoleOutcome.NameExists => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        JobRoleOutcome.CategoryInvalid => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        JobRoleOutcome.HeadRoleShared => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobRoleLogMessages.DeleteJobRoleFailed, id, userContext.InstitutionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
