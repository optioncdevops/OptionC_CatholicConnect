namespace CatholicConnect.Institution.API.Controllers.Staff
{
    /// <summary>
    /// API controller of the Staff page of the Institution portal (feature 3; decisions IN10, IN15, IN25, IN29; Institutions phase IN3 item IN3-4). Every action needs an
    /// Institution token for an institution and the Staff right (FeatureAccessFilter: reading needs View, writing Manage); Can Sign In and the Admin flag are the Admin's only
    /// (the service and the procedure check it). The institution and the caller come from the token, never from the request.
    /// Service Responsibility:
    /// - IStaffService reads and writes the staff rows and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(InstitutionFeature.Staff)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Institution)]
    [SwaggerTag(InstitutionSwaggerOperationDocs.Staff.ControllerDescription)]
    public class StaffController(IStaffService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the institution's staff.
        /// </summary>
        /// <remarks>
        /// Purpose: The Staff list (server-bound).
        /// Request Flow: Client API GET -> StaffController.GetStaffList() -> IStaffService.GetStaffListAsync() -> Database.
        /// Validation Details: StaffQueryDTOValidator runs before the action; FeatureAccessFilter checks the Staff right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.GetStaffListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of StaffListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the filters.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Staff.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetStaffList)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.Staff.GetStaffListSummary, Description = InstitutionSwaggerOperationDocs.Staff.GetStaffListDescription)]
        public async Task<IActionResult> GetStaffList([FromQuery] StaffQueryDTO query)
        {
            return ApiResultArgs(await service.GetStaffListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one staff row and the person's role history.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form and the details page.
        /// Request Flow: Client API GET -> StaffController.GetStaff() -> IStaffService.GetStaffAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Staff right first.
        /// Business Logic: None at the controller level; a row of another institution answers 404.
        /// Service Interaction: Calls IStaffService.GetStaffAsync().
        /// Response Details: Standard ResultArgs holding a StaffDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The staff row.</param>
        /// <returns>The row and its history.</returns>
        /// <response code="200">The row.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Staff.</response>
        /// <response code="404">No such row in the institution.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetStaff)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.Staff.GetStaffSummary, Description = InstitutionSwaggerOperationDocs.Staff.GetStaffDescription)]
        public async Task<IActionResult> GetStaff([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetStaffAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Searches the members, pastors or religious of the institution's diocese for the staff form.
        /// </summary>
        /// <remarks>
        /// Purpose: The person picker of Add Staff.
        /// Request Flow: Client API GET -> StaffController.GetStaffPeople() -> IStaffService.SearchPeopleAsync() -> Database.
        /// Validation Details: StaffPersonQueryDTOValidator runs before the action; FeatureAccessFilter checks the Staff right first, Manage although it is a GET (only a person
        /// who may add staff searches the diocese).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.SearchPeopleAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of StaffPersonResult (name, parish and kind only, no contact data) with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The kind of person, the search text (at least 3 characters, matched at the start of the names or the e-mail) and the page.</param>
        /// <returns>The page of people.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No Manage right on Staff.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(InstitutionFeature.Staff, RequiresWrite = true)]
        [ActionName(ApiActionName.Institution.GetStaffPeople)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.Staff.GetStaffPeopleSummary, Description = InstitutionSwaggerOperationDocs.Staff.GetStaffPeopleDescription)]
        public async Task<IActionResult> GetStaffPeople([FromQuery] StaffPersonQueryDTO query)
        {
            return ApiResultArgs(await service.SearchPeopleAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a staff row.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of Add Staff.
        /// Request Flow: Client API POST -> StaffController.SaveStaff() -> IStaffService.AddStaffAsync() -> Database.
        /// Validation Details: StaffDTOValidator runs before the action; FeatureAccessFilter checks the Staff right (Manage) first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.AddStaffAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The person and the row's fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No Manage right on Staff.</response>
        /// <response code="409">The person already holds the role, or is assigned here by the congregation.</response>
        /// <response code="422">The job role or the person is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Institution.SaveStaff)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.Staff.SaveStaffSummary, Description = InstitutionSwaggerOperationDocs.Staff.SaveStaffDescription)]
        public async Task<IActionResult> SaveStaff([FromBody] StaffDTO input)
        {
            return ApiResultArgs(await service.AddStaffAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a current staff row; a role change keeps the history.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of Edit Staff.
        /// Request Flow: Client API PUT -> StaffController.UpdateStaff() -> IStaffService.UpdateStaffAsync() -> Database.
        /// Validation Details: StaffUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Staff right (Manage) first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.UpdateStaffAsync().
        /// Response Details: Standard ResultArgs holding the id of the current row with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The row and its fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No Manage right on Staff, or an Admin row changed by someone who is not the Admin.</response>
        /// <response code="404">No such row in the institution.</response>
        /// <response code="409">A congregation row, an ended row, or a duplicate.</response>
        /// <response code="422">The job role or the Date From of the new role is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Institution.UpdateStaff)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.Staff.UpdateStaffSummary, Description = InstitutionSwaggerOperationDocs.Staff.UpdateStaffDescription)]
        public async Task<IActionResult> UpdateStaff([FromBody] StaffUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateStaffAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Ends a current staff row.
        /// </summary>
        /// <remarks>
        /// Purpose: The End action of the Staff list.
        /// Request Flow: Client API PUT -> StaffController.EndStaff() -> IStaffService.EndStaffAsync() -> Database.
        /// Validation Details: StaffEndDTOValidator runs before the action; FeatureAccessFilter checks the Staff right (Manage) first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.EndStaffAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The row and its last day.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No Manage right on Staff, or an Admin row ended by someone who is not the Admin.</response>
        /// <response code="404">No such row in the institution.</response>
        /// <response code="409">A congregation row, an ended row, or the last Admin.</response>
        /// <response code="422">Date To is before Date From.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Institution.EndStaff)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.Staff.EndStaffSummary, Description = InstitutionSwaggerOperationDocs.Staff.EndStaffDescription)]
        public async Task<IActionResult> EndStaff([FromBody] StaffEndDTO input)
        {
            return ApiResultArgs(await service.EndStaffAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Switches Can Sign In of a staff row on or off.
        /// </summary>
        /// <remarks>
        /// Purpose: The Can Sign In switch of the Staff list (Admin only).
        /// Request Flow: Client API PUT -> StaffController.SetStaffSignIn() -> IStaffService.SetStaffSignInAsync() -> Database and the invitation mail.
        /// Validation Details: StaffSignInDTOValidator runs before the action; FeatureAccessFilter checks the Staff right (Manage) first; the service checks the Admin role.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.SetStaffSignInAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The row and the switch.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Switched.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">Not the Institution Admin.</response>
        /// <response code="404">No such row in the institution.</response>
        /// <response code="409">An ended row, the last Admin, or nothing could be invited.</response>
        /// <response code="422">The person has no e-mail.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Institution.SetStaffSignIn)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.Staff.SetStaffSignInSummary, Description = InstitutionSwaggerOperationDocs.Staff.SetStaffSignInDescription)]
        public async Task<IActionResult> SetStaffSignIn([FromBody] StaffSignInDTO input)
        {
            return ApiResultArgs(await service.SetStaffSignInAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Marks or unmarks a staff row as Admin.
        /// </summary>
        /// <remarks>
        /// Purpose: The Make Admin / Remove Admin action of the Staff list (Admin only).
        /// Request Flow: Client API PUT -> StaffController.SetStaffAdmin() -> IStaffService.SetStaffAdminAsync() -> Database.
        /// Validation Details: StaffAdminDTOValidator runs before the action; FeatureAccessFilter checks the Staff right (Manage) first; the service checks the Admin role.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.SetStaffAdminAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The row and the flag.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">Not the Institution Admin.</response>
        /// <response code="404">No such row in the institution.</response>
        /// <response code="409">An ended row or the last Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Institution.SetStaffAdmin)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.Staff.SetStaffAdminSummary, Description = InstitutionSwaggerOperationDocs.Staff.SetStaffAdminDescription)]
        public async Task<IActionResult> SetStaffAdmin([FromBody] StaffAdminDTO input)
        {
            return ApiResultArgs(await service.SetStaffAdminAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a staff row entered by mistake.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Staff list.
        /// Request Flow: Client API DELETE -> StaffController.DeleteStaff() -> IStaffService.DeleteStaffAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Staff right (Manage) first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.DeleteStaffAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The staff row.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No Manage right on Staff, or an Admin row deleted by someone who is not the Admin.</response>
        /// <response code="404">No such row in the institution.</response>
        /// <response code="409">A congregation row or the last Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Institution.DeleteStaff)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.Staff.DeleteStaffSummary, Description = InstitutionSwaggerOperationDocs.Staff.DeleteStaffDescription)]
        public async Task<IActionResult> DeleteStaff([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteStaffAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
