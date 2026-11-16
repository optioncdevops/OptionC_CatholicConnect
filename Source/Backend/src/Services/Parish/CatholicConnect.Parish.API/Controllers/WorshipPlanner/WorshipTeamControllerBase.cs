namespace CatholicConnect.Parish.API.Controllers.WorshipPlanner
{
    /// <summary>
    /// The shared actions of the worship team controllers of the Parish microservice: the teams with their members (a user of the parish with a worship role,
    /// active or not). Each derived controller fixes the scope of its teams (the parish-level teams of the Teams and Roles page, or the teams of one worship
    /// service) and carries the menu feature of its page, so the right of that page is checked on the server.
    /// Service Responsibility:
    /// - IWorshipTeamService applies the business rules and returns ResultArgs; the parish and the user are the token's, the scope the controller's.
    /// </summary>
    /// <param name="service">The worship team service.</param>
    public abstract class WorshipTeamControllerBase(IWorshipTeamService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the teams of the controller's scope with their member counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The Teams grid (Teams and Roles page, or the Teams tab of a service).
        /// Request Flow: Client API GET -> {Scope}TeamController.GetWorshipTeams() -> IWorshipTeamService.GetTeamsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the page of the derived controller.
        /// Business Logic: None at the controller level; the scope is the derived controller's (ToScope); delegates to the service layer.
        /// Service Interaction: Calls IWorshipTeamService.GetTeamsAsync() with the scope.
        /// Response Details: Standard ResultArgs holding the teams with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="serviceId">The worship service of a service team (ignored by the parish-level teams).</param>
        /// <returns>The teams.</returns>
        /// <response code="200">The teams.</response>
        /// <response code="403">No right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetWorshipTeams)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipTeam.GetWorshipTeamsSummary, Description = ParishSwaggerOperationDocs.WorshipTeam.GetWorshipTeamsDescription)]
        public async Task<IActionResult> GetWorshipTeams([FromQuery] int? serviceId)
        {
            return ApiResultArgs(await service.GetTeamsAsync(ToScope(serviceId)), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one team of the controller's scope with its members.
        /// </summary>
        /// <remarks>
        /// Purpose: The team form in edit mode.
        /// Request Flow: Client API GET -> {Scope}TeamController.GetWorshipTeam() -> IWorshipTeamService.GetTeamAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the page of the derived controller.
        /// Business Logic: None at the controller level; the scope is the derived controller's (ToScope); delegates to the service layer.
        /// Service Interaction: Calls IWorshipTeamService.GetTeamAsync() with the scope.
        /// Response Details: Standard ResultArgs holding WorshipTeamResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The team identifier.</param>
        /// <param name="serviceId">The worship service of a service team (ignored by the parish-level teams).</param>
        /// <returns>The team.</returns>
        /// <response code="200">The team.</response>
        /// <response code="403">No right on the page.</response>
        /// <response code="404">No such team of the parish in the scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetWorshipTeam)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipTeam.GetWorshipTeamSummary, Description = ParishSwaggerOperationDocs.WorshipTeam.GetWorshipTeamDescription)]
        public async Task<IActionResult> GetWorshipTeam([FromQuery] int id, [FromQuery] int? serviceId)
        {
            return ApiResultArgs(await service.GetTeamAsync(ToScope(serviceId), id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the team form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Role select of a member row and the sign-in role filter of the user select.
        /// Request Flow: Client API GET -> {Scope}TeamController.GetWorshipTeamOptions() -> IWorshipTeamService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the page of the derived controller.
        /// Business Logic: None at the controller level; the scope is the derived controller's (ToScope); delegates to the service layer.
        /// Service Interaction: Calls IWorshipTeamService.GetOptionsAsync() with the scope.
        /// Response Details: Standard ResultArgs holding WorshipTeamOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="serviceId">The worship service of a service team (ignored by the parish-level teams).</param>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetWorshipTeamOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipTeam.GetWorshipTeamOptionsSummary, Description = ParishSwaggerOperationDocs.WorshipTeam.GetWorshipTeamOptionsDescription)]
        public async Task<IActionResult> GetWorshipTeamOptions([FromQuery] int? serviceId)
        {
            return ApiResultArgs(await service.GetOptionsAsync(ToScope(serviceId)), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the active users of the parish, only those holding a sign-in role when one is given.
        /// </summary>
        /// <remarks>
        /// Purpose: The User select of a member row.
        /// Request Flow: Client API GET -> {Scope}TeamController.GetWorshipTeamUsers() -> IWorshipTeamService.GetUsersAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the page of the derived controller.
        /// Business Logic: None at the controller level; the scope is the derived controller's (ToScope); delegates to the service layer.
        /// Service Interaction: Calls IWorshipTeamService.GetUsersAsync() with the scope.
        /// Response Details: Standard ResultArgs holding the users (Id, Name) with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="roleId">The sign-in role (dbo.Role), or null for every user.</param>
        /// <param name="serviceId">The worship service of a service team (ignored by the parish-level teams).</param>
        /// <returns>The users.</returns>
        /// <response code="200">The users.</response>
        /// <response code="403">No right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetWorshipTeamUsers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipTeam.GetWorshipTeamUsersSummary, Description = ParishSwaggerOperationDocs.WorshipTeam.GetWorshipTeamUsersDescription)]
        public async Task<IActionResult> GetWorshipTeamUsers([FromQuery] int? roleId, [FromQuery] int? serviceId)
        {
            return ApiResultArgs(await service.GetUsersAsync(ToScope(serviceId), roleId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a team with its members to the controller's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the team form in add mode.
        /// Request Flow: Client API POST -> {Scope}TeamController.SaveWorshipTeam() -> IWorshipTeamService.AddTeamAsync() -> Database.
        /// Validation Details: WorshipTeamDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the page of the derived controller.
        /// Business Logic: None at the controller level; the scope is the derived controller's (ToScope of the body's ServiceId); delegates to the service layer.
        /// Service Interaction: Calls IWorshipTeamService.AddTeamAsync() with the scope.
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the page.</response>
        /// <response code="404">The service is not a service of the parish.</response>
        /// <response code="409">The name exists in the scope.</response>
        /// <response code="422">A member is not an active user, or a role is not a worship role, of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveWorshipTeam)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipTeam.SaveWorshipTeamSummary, Description = ParishSwaggerOperationDocs.WorshipTeam.SaveWorshipTeamDescription)]
        public async Task<IActionResult> SaveWorshipTeam([FromBody] WorshipTeamDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            return ApiResultArgs(await service.AddTeamAsync(ToScope(input.ServiceId), input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a team of the controller's scope and replaces its members.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the team form in edit mode.
        /// Request Flow: Client API PUT -> {Scope}TeamController.UpdateWorshipTeam() -> IWorshipTeamService.UpdateTeamAsync() -> Database.
        /// Validation Details: WorshipTeamUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the page of the derived controller.
        /// Business Logic: None at the controller level; the scope is the derived controller's (ToScope of the body's ServiceId); delegates to the service layer.
        /// Service Interaction: Calls IWorshipTeamService.UpdateTeamAsync() with the scope.
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the page.</response>
        /// <response code="404">No such team of the parish in the scope.</response>
        /// <response code="409">The name exists in the scope.</response>
        /// <response code="422">A member is not an active user, or a role is not a worship role, of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateWorshipTeam)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipTeam.UpdateWorshipTeamSummary, Description = ParishSwaggerOperationDocs.WorshipTeam.UpdateWorshipTeamDescription)]
        public async Task<IActionResult> UpdateWorshipTeam([FromBody] WorshipTeamUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            return ApiResultArgs(await service.UpdateTeamAsync(ToScope(input.ServiceId), input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a team of the controller's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Teams grid.
        /// Request Flow: Client API DELETE -> {Scope}TeamController.DeleteWorshipTeam() -> IWorshipTeamService.DeleteTeamAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the page of the derived controller.
        /// Business Logic: None at the controller level; the scope is the derived controller's (ToScope); delegates to the service layer.
        /// Service Interaction: Calls IWorshipTeamService.DeleteTeamAsync() with the scope.
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The team identifier.</param>
        /// <param name="serviceId">The worship service of a service team (ignored by the parish-level teams).</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the page.</response>
        /// <response code="404">No such team of the parish in the scope.</response>
        /// <response code="409">A schedule item uses the team.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteWorshipTeam)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipTeam.DeleteWorshipTeamSummary, Description = ParishSwaggerOperationDocs.WorshipTeam.DeleteWorshipTeamDescription)]
        public async Task<IActionResult> DeleteWorshipTeam([FromQuery] int id, [FromQuery] int? serviceId)
        {
            return ApiResultArgs(await service.DeleteTeamAsync(ToScope(serviceId), id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods

        #region Scope

        /// <summary>
        /// Turns the worship service the request names into the scope of the derived controller's teams.
        /// </summary>
        /// <param name="serviceId">The worship service the request names, or null.</param>
        /// <returns>The scope: null for the parish-level teams, else the worship service (0 when the request names none, so the procedure answers not found).</returns>
        protected abstract int? ToScope(int? serviceId);

        #endregion Scope
    }
}
