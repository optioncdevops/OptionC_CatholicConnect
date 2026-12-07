namespace CatholicConnect.Seminary.API.Controllers.Staff
{
    /// <summary>
    /// API controller of Administration > Staff And Rights (feature 12; URD 3.3.1, 4.2, 7.11): the staff, the User Rights matrix and the passwords the Admin types. Every action needs a
    /// Seminary Portal token with an entered seminary and the right on the feature; every change also needs the Administration permission group.
    /// Service Responsibility:
    /// - IStaffService applies the rules and returns ResultArgs; the seminary and the caller are always the ones of the token.
    /// </summary>
    [Authorize]
    [FeatureAccess(SeminaryFeature.StaffAndRights)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Seminary)]
    [SwaggerTag(SeminarySwaggerOperationDocs.Staff.ControllerDescription)]
    public class StaffController(IStaffService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the staff of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list (server-side paging, search and sort).
        /// Request Flow: Client API GET -> StaffController.GetStaffList() -> IStaffService.GetListAsync() -> Database.
        /// Validation Details: StaffQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Staff And Rights.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of StaffListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetStaffList)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Staff.GetStaffListSummary, Description = SeminarySwaggerOperationDocs.Staff.GetStaffListDescription)]
        public async Task<IActionResult> GetStaffList([FromQuery] StaffQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one staff member of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Staff form.
        /// Request Flow: Client API GET -> StaffController.GetStaff() -> IStaffService.GetByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Staff And Rights.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.GetByIdAsync().
        /// Response Details: Standard ResultArgs holding a StaffResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The Seminary.Staff identifier.</param>
        /// <returns>The staff member.</returns>
        /// <response code="200">The staff member.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">Not a staff member of the seminary.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetStaff)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Staff.GetStaffSummary, Description = SeminarySwaggerOperationDocs.Staff.GetStaffDescription)]
        public async Task<IActionResult> GetStaff(int id)
        {
            return ApiResultArgs(await service.GetByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the User Rights matrix of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Staff And Rights > User Rights.
        /// Request Flow: Client API GET -> StaffController.GetUserRights() -> IStaffService.GetRightsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Staff And Rights.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.GetRightsAsync().
        /// Response Details: Standard ResultArgs holding the UserRightResult rows with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The rows.</returns>
        /// <response code="200">The rows.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetUserRights)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Staff.GetUserRightsSummary, Description = SeminarySwaggerOperationDocs.Staff.GetUserRightsDescription)]
        public async Task<IActionResult> GetUserRights()
        {
            return ApiResultArgs(await service.GetRightsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the Add Staff and Edit Staff form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Role, Prefix, Country and State dropdowns.
        /// Request Flow: Client API GET -> StaffController.GetStaffOptions() -> IStaffService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Staff And Rights.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding a StaffOptionsResult (Roles, Prefixes, Countries, States) with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetStaffOptions)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Staff.GetStaffOptionsSummary, Description = SeminarySwaggerOperationDocs.Staff.GetStaffOptionsDescription)]
        public async Task<IActionResult> GetStaffOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the photo of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo shown on the Add Staff and Edit Staff page.
        /// Request Flow: Client API GET -> StaffController.GetStaffPhoto() -> IStaffService.GetPhotoAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on Staff And Rights.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.GetPhotoAsync().
        /// Response Details: The image (PNG or JPEG) with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The Seminary.Staff identifier.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The staff member has no photo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetStaffPhoto)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Staff.GetStaffPhotoSummary, Description = SeminarySwaggerOperationDocs.Staff.GetStaffPhotoDescription)]
        public async Task<IActionResult> GetStaffPhoto(int id)
        {
            return ApiFileResultArgs(await service.GetPhotoAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Staff.
        /// Request Flow: Client API POST -> StaffController.SaveStaff() -> IStaffService.AddAsync() -> Database.
        /// Validation Details: StaffDTOValidator runs before the action; FeatureAccessFilter checks Read/Write and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.AddAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The staff member.</param>
        /// <returns>The new id.</returns>
        /// <response code="201">The staff member was added.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="409">Already a staff member of the seminary.</response>
        /// <response code="422">A new account needs a password.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [FeatureAccess(SeminaryFeature.StaffAndRights, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.SaveStaff)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Staff.SaveStaffSummary, Description = SeminarySwaggerOperationDocs.Staff.SaveStaffDescription)]
        public async Task<IActionResult> SaveStaff([FromBody] StaffDTO input)
        {
            return ApiResultArgs(await service.AddAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Staff.
        /// Request Flow: Client API PUT -> StaffController.UpdateStaff() -> IStaffService.UpdateAsync() -> Database.
        /// Validation Details: StaffUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.UpdateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The staff member.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The staff member was changed.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="404">Not a staff member of the seminary.</response>
        /// <response code="422">The change would take the caller's own Administration group or the Administrator's permissions.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.StaffAndRights, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.UpdateStaff)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Staff.UpdateStaffSummary, Description = SeminarySwaggerOperationDocs.Staff.UpdateStaffDescription)]
        public async Task<IActionResult> UpdateStaff([FromBody] StaffUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Ends the access of a staff member today.
        /// </summary>
        /// <remarks>
        /// Purpose: End Access.
        /// Request Flow: Client API PUT -> StaffController.EndStaffAccess() -> IStaffService.EndAccessAsync() -> Database.
        /// Validation Details: StaffIdDTOValidator runs before the action; FeatureAccessFilter checks Read/Write and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.EndAccessAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The staff member.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The access was ended.</response>
        /// <response code="400">No staff member was named.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="404">Not a staff member of the seminary.</response>
        /// <response code="422">The Administrator, or the caller's own access.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.StaffAndRights, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.EndStaffAccess)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Staff.EndStaffAccessSummary, Description = SeminarySwaggerOperationDocs.Staff.EndStaffAccessDescription)]
        public async Task<IActionResult> EndStaffAccess([FromBody] StaffIdDTO input)
        {
            return ApiResultArgs(await service.EndAccessAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Saves the User Rights matrix.
        /// </summary>
        /// <remarks>
        /// Purpose: User Rights > Save (applies at the next sign-in).
        /// Request Flow: Client API PUT -> StaffController.SaveUserRights() -> IStaffService.SaveRightsAsync() -> Database.
        /// Validation Details: UserRightsDTOValidator runs before the action; FeatureAccessFilter checks Read/Write and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.SaveRightsAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="input">The rows.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The rights were saved.</response>
        /// <response code="400">A row is invalid.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.StaffAndRights, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.SaveUserRights)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Staff.SaveUserRightsSummary, Description = SeminarySwaggerOperationDocs.Staff.SaveUserRightsDescription)]
        public async Task<IActionResult> SaveUserRights([FromBody] UserRightsDTO input)
        {
            return ApiResultArgs(await service.SaveRightsAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Replaces the password of a staff member's account.
        /// </summary>
        /// <remarks>
        /// Purpose: Set Password (the Admin types it and tells the person; owner decision 2026-11-30).
        /// Request Flow: Client API PUT -> StaffController.SetStaffPassword() -> IStaffService.SetPasswordAsync() -> Database.
        /// Validation Details: StaffPasswordDTOValidator runs before the action; FeatureAccessFilter checks Read/Write and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.SetPasswordAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The staff member and the password.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The password was replaced.</response>
        /// <response code="400">The password does not follow the rule.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="404">Not a staff member of the seminary.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.StaffAndRights, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.SetStaffPassword)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Staff.SetStaffPasswordSummary, Description = SeminarySwaggerOperationDocs.Staff.SetStaffPasswordDescription)]
        public async Task<IActionResult> SetStaffPassword([FromBody] StaffPasswordDTO input)
        {
            return ApiResultArgs(await service.SetPasswordAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Saves the photo of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Staff and Edit Staff, the photo.
        /// Request Flow: Client API PUT (multipart form) -> StaffController.SaveStaffPhoto() -> IStaffService.SavePhotoAsync() -> File folder and Database.
        /// Validation Details: StaffPhotoDTOValidator runs before the action; FeatureAccessFilter checks Read/Write and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.SavePhotoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 415, 500.
        /// </remarks>
        /// <param name="input">The staff member and the image.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The photo is saved.</response>
        /// <response code="400">No file, or a file larger than 1 MB.</response>
        /// <response code="403">No Read/Write right, or no Administration group.</response>
        /// <response code="404">Not a staff member of the seminary.</response>
        /// <response code="415">The file is not a PNG or JPEG image.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.StaffAndRights, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.SaveStaffPhoto)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Staff.SaveStaffPhotoSummary, Description = SeminarySwaggerOperationDocs.Staff.SaveStaffPhotoDescription)]
        public async Task<IActionResult> SaveStaffPhoto([FromForm] StaffPhotoDTO input)
        {
            return ApiResultArgs(await service.SavePhotoAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Makes the sign-in account of a staff member active or inactive.
        /// </summary>
        /// <remarks>
        /// Purpose: The Active switch of the staff list.
        /// Request Flow: Client API PUT -> StaffController.SetStaffActive() -> IStaffService.SetActiveAsync() -> Database.
        /// Validation Details: StaffActiveDTOValidator runs before the action; FeatureAccessFilter checks Read/Write and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.SetActiveAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The staff member and the value.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The account is active or inactive.</response>
        /// <response code="400">No staff member is named.</response>
        /// <response code="403">No Read/Write right, or no Administration group.</response>
        /// <response code="404">Not a staff member of the seminary.</response>
        /// <response code="422">The Administrator and the caller's own account cannot be made inactive.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.StaffAndRights, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.SetStaffActive)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Staff.SetStaffActiveSummary, Description = SeminarySwaggerOperationDocs.Staff.SetStaffActiveDescription)]
        public async Task<IActionResult> SetStaffActive([FromBody] StaffActiveDTO input)
        {
            return ApiResultArgs(await service.SetActiveAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the photo of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Staff, remove the photo.
        /// Request Flow: Client API DELETE -> StaffController.DeleteStaffPhoto() -> IStaffService.DeletePhotoAsync() -> Database and file folder.
        /// Validation Details: StaffIdDTOValidator runs before the action; FeatureAccessFilter checks Read/Write and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.DeletePhotoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The staff member.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The photo is removed.</response>
        /// <response code="403">No Read/Write right, or no Administration group.</response>
        /// <response code="404">Not a staff member of the seminary.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [FeatureAccess(SeminaryFeature.StaffAndRights, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.DeleteStaffPhoto)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Staff.DeleteStaffPhotoSummary, Description = SeminarySwaggerOperationDocs.Staff.DeleteStaffPhotoDescription)]
        public async Task<IActionResult> DeleteStaffPhoto([FromQuery] StaffIdDTO input)
        {
            return ApiResultArgs(await service.DeletePhotoAsync(input), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
