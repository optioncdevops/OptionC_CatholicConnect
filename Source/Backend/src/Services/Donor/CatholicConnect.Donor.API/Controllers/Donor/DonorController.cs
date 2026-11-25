namespace CatholicConnect.Donor.API.Controllers.Donor
{
    /// <summary>
    /// API controller for the donors of the Admin's organisation (legacy donor list, Add Donor, the Admin's donor edit and Donor Rights): list,
    /// groups, add, edit, password, photo, promote / demote, delete and the donor access rights. Admin only; the organisation is always the one
    /// of the token and the role is re-checked on the server by DonorRoleAccessFilter. A member of another organisation answers 404.
    /// Service Responsibility:
    /// - IDonorService runs the donor procedure, stores and serves the photos, and returns ResultArgs.
    /// </summary>
    [Authorize]
    [DonorRoleAccess(DonorRole.Admin)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.Donor.ControllerDescription)]
    public class DonorController(IDonorService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the members of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Individual Donors tab of the donor list.
        /// Request Flow: Client API GET -> DonorController.GetList() -> IDonorService.GetListAsync() -> Database.
        /// Validation Details: DonorListQueryDTOValidator runs before the action (paging, search, sort, dateTo not before dateFrom).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonorService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of DonorListResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">pageNumber, pageSize, search, sortBy (name, email, joined), sortDescending, dateFrom, dateTo.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin of the organisation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetList)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Donor.GetListSummary, Description = DonorSwaggerOperationDocs.Donor.GetListDescription)]
        public async Task<IActionResult> GetList([FromQuery] DonorListQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the profile and history of one member.
        /// </summary>
        /// <remarks>
        /// Purpose: The detail view and the edit form.
        /// Request Flow: Client API GET -> DonorController.GetById() -> IDonorService.GetByIdAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonorService.GetByIdAsync().
        /// Response Details: Standard ResultArgs holding a DonorProfileResult with status 200, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="donorId">The member.</param>
        /// <returns>The profile.</returns>
        /// <response code="200">The profile.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin of the organisation.</response>
        /// <response code="404">Not a member of the organisation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetById)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Donor.GetByIdSummary, Description = DonorSwaggerOperationDocs.Donor.GetByIdDescription)]
        public async Task<IActionResult> GetById([FromQuery] int donorId)
        {
            return ApiResultArgs(await service.GetByIdAsync(donorId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the photo of a member as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a member's photo; the browser never receives a path.
        /// Request Flow: Client API GET -> DonorController.GetPhoto() -> IDonorService.GetPhotoAsync() -> Database and file folder.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonorService.GetPhotoAsync().
        /// Response Details: The image file with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="donorId">The member.</param>
        /// <returns>The image file.</returns>
        /// <response code="200">The image file.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin of the organisation.</response>
        /// <response code="404">Not a member, no photo, or the file is missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetPhoto)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Donor.GetPhotoSummary, Description = DonorSwaggerOperationDocs.Donor.GetPhotoDescription)]
        public async Task<IActionResult> GetPhoto([FromQuery] int donorId)
        {
            return ApiFileResultArgs(await service.GetPhotoAsync(donorId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the groups of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Group Donors tab of the donor list.
        /// Request Flow: Client API GET -> DonorController.GetGroups() -> IDonorService.GetGroupsAsync() -> Database.
        /// Validation Details: DonorQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonorService.GetGroupsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of GroupListResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">pageNumber, pageSize, search (group name prefix), sortBy (name, created), sortDescending.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin of the organisation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetGroups)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Donor.GetGroupsSummary, Description = DonorSwaggerOperationDocs.Donor.GetGroupsDescription)]
        public async Task<IActionResult> GetGroups([FromQuery] DonorQueryDTO query)
        {
            return ApiResultArgs(await service.GetGroupsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the members of a group of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The group members modal.
        /// Request Flow: Client API GET -> DonorController.GetGroupMembers() -> IDonorService.GetGroupMembersAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonorService.GetGroupMembersAsync().
        /// Response Details: Standard ResultArgs holding [GroupMemberResult] with status 200, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>The members.</returns>
        /// <response code="200">The members.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin of the organisation.</response>
        /// <response code="404">Not a group of the organisation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetGroupMembers)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Donor.GetGroupMembersSummary, Description = DonorSwaggerOperationDocs.Donor.GetGroupMembersDescription)]
        public async Task<IActionResult> GetGroupMembers([FromQuery] int groupId)
        {
            return ApiResultArgs(await service.GetGroupMembersAsync(groupId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the donor access rights.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donor Rights page.
        /// Request Flow: Client API GET -> DonorController.GetRights() -> IDonorService.GetRightsAsync() -> Database.
        /// Validation Details: DonorQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonorService.GetRightsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of DonorRightResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">pageNumber, pageSize, search (name or e-mail prefix), sortBy (name, email), sortDescending.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin of the organisation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetRights)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Donor.GetRightsSummary, Description = DonorSwaggerOperationDocs.Donor.GetRightsDescription)]
        public async Task<IActionResult> GetRights([FromQuery] DonorQueryDTO query)
        {
            return ApiResultArgs(await service.GetRightsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the default date range of the donor list.
        /// </summary>
        /// <remarks>
        /// Purpose: The default Date From / Date To of the donor list's join-date filter (every row shows on the first load).
        /// Request Flow: Client API GET -> DonorController.GetDateRange() -> IDonorService.GetDateRangeAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonorService.GetDateRangeAsync().
        /// Response Details: Standard ResultArgs holding a ListDateRangeResult (dateFrom, dateTo; null when no member) with status 200, 401, 403 or 500.
        /// </remarks>
        /// <returns>The range.</returns>
        /// <response code="200">The range.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin of the organisation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetDateRange)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Donor.GetDateRangeSummary, Description = DonorSwaggerOperationDocs.Donor.GetDateRangeDescription)]
        public async Task<IActionResult> GetDateRange()
        {
            return ApiResultArgs(await service.GetDateRangeAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a donor to the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Donor.
        /// Request Flow: Client API POST -> DonorController.Create() -> IDonorService.CreateAsync() -> Database.
        /// Validation Details: DonorCreateDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonorService.CreateAsync().
        /// Response Details: Standard ResultArgs holding { outcome, userId } with status 201 or 200, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The profile, the e-mail and the first password.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">A new account was created.</response>
        /// <response code="200">An existing account joined the organisation, or a deleted member was restored.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin of the organisation.</response>
        /// <response code="409">The e-mail is already a member of the organisation.</response>
        /// <response code="422">The account with the e-mail is deleted, or a state or country is not in the look-up lists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.Create)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Donor.CreateSummary, Description = DonorSwaggerOperationDocs.Donor.CreateDescription)]
        public async Task<IActionResult> Create([FromBody] DonorCreateDTO input)
        {
            return ApiResultArgs(await service.CreateAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Stores the photo of a member.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload of the donor edit.
        /// Request Flow: Client API POST (multipart) -> DonorController.UploadPhoto() -> IDonorService.UploadPhotoAsync() -> File folder and Database.
        /// Validation Details: DonorPhotoDTOValidator runs before the action (PNG, JPG or GIF by extension and content, at most 1 MB).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonorService.UploadPhotoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The form fields donorId and file.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">No file, too large, or not a PNG, JPG or GIF.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin of the organisation.</response>
        /// <response code="404">Not a member of the organisation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.UploadPhoto)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Donor.UploadPhotoSummary, Description = DonorSwaggerOperationDocs.Donor.UploadPhotoDescription)]
        public async Task<IActionResult> UploadPhoto([FromForm] DonorPhotoDTO input)
        {
            return ApiResultArgs(await service.UploadPhotoAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the profile of a member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Admin's donor edit.
        /// Request Flow: Client API PUT -> DonorController.Update() -> IDonorService.UpdateAsync() -> Database.
        /// Validation Details: DonorUpdateDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonorService.UpdateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The member and the profile.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin of the organisation.</response>
        /// <response code="404">Not a member of the organisation.</response>
        /// <response code="422">A state or country is not in the look-up lists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Donor.Update)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Donor.UpdateSummary, Description = DonorSwaggerOperationDocs.Donor.UpdateDescription)]
        public async Task<IActionResult> Update([FromBody] DonorUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Sets the password of a donor.
        /// </summary>
        /// <remarks>
        /// Purpose: The Set Password dialog.
        /// Request Flow: Client API PUT -> DonorController.SetPassword() -> IDonorService.SetPasswordAsync() -> Database.
        /// Validation Details: DonorPasswordDTOValidator runs before the action (the strength rule).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonorService.SetPasswordAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">{ donorId, newPassword }.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The password was set.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin of the organisation.</response>
        /// <response code="404">Not a member of the organisation.</response>
        /// <response code="422">The member is not a donor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Donor.SetPassword)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Donor.SetPasswordSummary, Description = DonorSwaggerOperationDocs.Donor.SetPasswordDescription)]
        public async Task<IActionResult> SetPassword([FromBody] DonorPasswordDTO input)
        {
            return ApiResultArgs(await service.SetPasswordAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Promotes a donor to Admin or demotes an Admin promoted from donor.
        /// </summary>
        /// <remarks>
        /// Purpose: Promote / Demote of the donor list.
        /// Request Flow: Client API PUT -> DonorController.ChangeRole() -> IDonorService.ChangeRoleAsync() -> Database.
        /// Validation Details: DonorRoleDTOValidator runs before the action (role 2 or 3).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonorService.ChangeRoleAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">{ donorId, roleId }.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The role was changed.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin of the organisation.</response>
        /// <response code="404">Not a member of the organisation.</response>
        /// <response code="422">Not a donor to promote, not an Admin promoted from donor, or the caller himself.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Donor.ChangeRole)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Donor.ChangeRoleSummary, Description = DonorSwaggerOperationDocs.Donor.ChangeRoleDescription)]
        public async Task<IActionResult> ChangeRole([FromBody] DonorRoleDTO input)
        {
            return ApiResultArgs(await service.ChangeRoleAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Saves the donor access rights of one page.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of Donor Rights.
        /// Request Flow: Client API PUT -> DonorController.SaveRights() -> IDonorService.SaveRightsAsync() -> Database.
        /// Validation Details: DonorAccessDTOValidator runs before the action (1 to 100 distinct rows).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonorService.SaveRightsAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="input">{ items: [{ userId, isDmsAccess }] }.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin of the organisation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Donor.SaveRights)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Donor.SaveRightsSummary, Description = DonorSwaggerOperationDocs.Donor.SaveRightsDescription)]
        public async Task<IActionResult> SaveRights([FromBody] DonorAccessDTO input)
        {
            return ApiResultArgs(await service.SaveRightsAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes a donor from the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete of the donor list.
        /// Request Flow: Client API DELETE -> DonorController.Delete() -> IDonorService.DeleteAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonorService.DeleteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="donorId">The member.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin of the organisation.</response>
        /// <response code="404">Not a member of the organisation.</response>
        /// <response code="422">The member is not a donor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Donor.Delete)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Donor.DeleteSummary, Description = DonorSwaggerOperationDocs.Donor.DeleteDescription)]
        public async Task<IActionResult> Delete([FromQuery] int donorId)
        {
            return ApiResultArgs(await service.DeleteAsync(donorId), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
