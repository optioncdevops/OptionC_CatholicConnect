namespace CatholicConnect.Institution.API.Controllers.JobRole
{
    /// <summary>
    /// API controller of the Job Roles page of the Institution portal (decision IN32, Institutions phase IN3). Every action needs an Institution token for an institution and the
    /// Job Roles right (FeatureAccessFilter: GET needs View or Manage, any other verb needs Manage), except GetJobRoleOptions, which the staff form reads with the Staff right.
    /// The institution comes from the token, never from the request.
    /// Service Responsibility:
    /// - IJobRoleService lists, reads, adds, changes and deletes the institution's job roles and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(InstitutionFeature.JobRoles)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Institution)]
    [SwaggerTag(InstitutionSwaggerOperationDocs.JobRole.ControllerDescription)]
    public class JobRoleController(IJobRoleService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the institution's job roles.
        /// </summary>
        /// <remarks>
        /// Purpose: The Job Roles list.
        /// Request Flow: Client API GET -> JobRoleController.GetJobRoles() -> IJobRoleService.GetListAsync() -> Database.
        /// Validation Details: JobRoleQueryDTOValidator runs before the action; FeatureAccessFilter checks the Job Roles right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IJobRoleService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of JobRoleResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and status filter.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Job Roles.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetJobRoles)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.JobRole.GetJobRolesSummary, Description = InstitutionSwaggerOperationDocs.JobRole.GetJobRolesDescription)]
        public async Task<IActionResult> GetJobRoles([FromQuery] JobRoleQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one job role of the institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Job Role dialog.
        /// Request Flow: Client API GET -> JobRoleController.GetJobRoleById() -> IJobRoleService.GetByIdAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the Job Roles right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IJobRoleService.GetByIdAsync().
        /// Response Details: Standard ResultArgs holding a JobRoleResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The role identifier.</param>
        /// <returns>The role.</returns>
        /// <response code="200">The role.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Job Roles.</response>
        /// <response code="404">Not a role of the institution.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetJobRoleById)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.JobRole.GetJobRoleByIdSummary, Description = InstitutionSwaggerOperationDocs.JobRole.GetJobRoleByIdDescription)]
        public async Task<IActionResult> GetJobRoleById([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the institution's active job roles for the staff form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Job Role select of the staff form (IN32: active roles only).
        /// Request Flow: Client API GET -> JobRoleController.GetJobRoleOptions() -> IJobRoleService.GetOptionsAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the Staff right first (the action-level attribute wins over the Job Roles one of the class), so a staff member
        /// given Staff only can load the form.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IJobRoleService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding a list of JobRoleOptionResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The active roles.</returns>
        /// <response code="200">The roles.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Staff.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(InstitutionFeature.Staff)]
        [ActionName(ApiActionName.Institution.GetJobRoleOptions)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.JobRole.GetJobRoleOptionsSummary, Description = InstitutionSwaggerOperationDocs.JobRole.GetJobRoleOptionsDescription)]
        public async Task<IActionResult> GetJobRoleOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the active job role categories.
        /// </summary>
        /// <remarks>
        /// Purpose: The Category select of the job role dialog.
        /// Request Flow: Client API GET -> JobRoleController.GetJobRoleCategories() -> IJobRoleService.GetCategoriesAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the Job Roles right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IJobRoleService.GetCategoriesAsync().
        /// Response Details: Standard ResultArgs holding a list of JobRoleCategoryResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The categories.</returns>
        /// <response code="200">The categories.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Job Roles.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetJobRoleCategories)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.JobRole.GetJobRoleCategoriesSummary, Description = InstitutionSwaggerOperationDocs.JobRole.GetJobRoleCategoriesDescription)]
        public async Task<IActionResult> GetJobRoleCategories()
        {
            return ApiResultArgs(await service.GetCategoriesAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a job role to the institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Job Role dialog.
        /// Request Flow: Client API POST -> JobRoleController.SaveJobRole() -> IJobRoleService.AddAsync() -> Database.
        /// Validation Details: JobRoleBaseDTOValidator runs before the action; FeatureAccessFilter checks the Job Roles right (Manage) first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IJobRoleService.AddAsync().
        /// Response Details: Standard ResultArgs with status 201 and the new identifier, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The role fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No Manage right on Job Roles.</response>
        /// <response code="404">The institution was not found.</response>
        /// <response code="409">The name is taken.</response>
        /// <response code="422">The category is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Institution.SaveJobRole)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.JobRole.SaveJobRoleSummary, Description = InstitutionSwaggerOperationDocs.JobRole.SaveJobRoleDescription)]
        public async Task<IActionResult> SaveJobRole([FromBody] JobRoleBaseDTO input)
        {
            return ApiResultArgs(await service.AddAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a job role of the institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Job Role dialog.
        /// Request Flow: Client API PUT -> JobRoleController.UpdateJobRole() -> IJobRoleService.UpdateAsync() -> Database.
        /// Validation Details: JobRoleDTOValidator runs before the action; FeatureAccessFilter checks the Job Roles right (Manage) first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IJobRoleService.UpdateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The role and its fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No Manage right on Job Roles.</response>
        /// <response code="404">Not a role of the institution.</response>
        /// <response code="409">The name is taken.</response>
        /// <response code="422">The category is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Institution.UpdateJobRole)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.JobRole.UpdateJobRoleSummary, Description = InstitutionSwaggerOperationDocs.JobRole.UpdateJobRoleDescription)]
        public async Task<IActionResult> UpdateJobRole([FromBody] JobRoleDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a job role of the institution that no current staff row holds.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Job Roles list.
        /// Request Flow: Client API DELETE -> JobRoleController.DeleteJobRole() -> IJobRoleService.DeleteAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the Job Roles right (Manage) first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IJobRoleService.DeleteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The role identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No Manage right on Job Roles.</response>
        /// <response code="404">Not a role of the institution.</response>
        /// <response code="409">The role is held by current staff: deactivate it instead.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Institution.DeleteJobRole)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.JobRole.DeleteJobRoleSummary, Description = InstitutionSwaggerOperationDocs.JobRole.DeleteJobRoleDescription)]
        public async Task<IActionResult> DeleteJobRole([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
