namespace CatholicConnect.Parish.API.Controllers.Staff
{
    /// <summary>
    /// API controller for the Staff screens of the Parish microservice (menu feature "Staff"; the archived staff list and the restore of Archive Users carry the
    /// "Archive Users" feature on the action): the staff accounts of the signed-in user's parish with their roles, contact details and photo. Every action needs a
    /// signed-in user with the right on its feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IUserSignatureService (DPCommon) reads, stores and removes the signature of an account of the signed-in user's parish (never a Member).
    /// - IStaffService applies the business rules, stores the photo files and returns ResultArgs; the parish, the caller and the caller's role are the signed-in
    ///   user's, never values of the request; which roles may be given is decided on the server (decision P24); a password never appears in any answer.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Staff)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Staff.ControllerDescription)]
    public class StaffController(IStaffService service, IUserSignatureService signatureService): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the live, not archived staff of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Staff grid (server-side paging, search and sort).
        /// Request Flow: Client API GET -> StaffController.GetStaffList() -> IStaffService.GetStaffListAsync() -> Database.
        /// Validation Details: StaffQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.GetStaffListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of StaffBaseResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetStaffList)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Staff.GetStaffListSummary, Description = ParishSwaggerOperationDocs.Staff.GetStaffListDescription)]
        public async Task<IActionResult> GetStaffList([FromQuery] StaffQueryDTO query)
        {
            return ApiResultArgs(await service.GetStaffListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one staff member of the parish with the roles held.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form; the password is never part of the answer.
        /// Request Flow: Client API GET -> StaffController.GetStaff() -> IStaffService.GetStaffByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.GetStaffByIdAsync().
        /// Response Details: Standard ResultArgs holding a StaffDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The staff identifier.</param>
        /// <returns>The staff member and the roles.</returns>
        /// <response code="200">The staff member.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such staff member in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetStaff)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Staff.GetStaffSummary, Description = ParishSwaggerOperationDocs.Staff.GetStaffDescription)]
        public async Task<IActionResult> GetStaff([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetStaffByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the staff form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Role, Prefix, Blood Group, Mission Parish, Country and State selects and the code setting.
        /// Request Flow: Client API GET -> StaffController.GetStaffOptions() -> IStaffService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding a StaffOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetStaffOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Staff.GetStaffOptionsSummary, Description = ParishSwaggerOperationDocs.Staff.GetStaffOptionsDescription)]
        public async Task<IActionResult> GetStaffOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the photo of a staff member of the parish as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the photo on the staff form; the browser never receives a file path.
        /// Request Flow: Client API GET -> StaffController.GetStaffPhoto() -> IStaffService.GetPhotoAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.GetPhotoAsync().
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The staff identifier.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No photo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetStaffPhoto)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Staff.GetStaffPhotoSummary, Description = ParishSwaggerOperationDocs.Staff.GetStaffPhotoDescription)]
        public async Task<IActionResult> GetStaffPhoto([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetPhotoAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the archived staff of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff grid of Archive Users.
        /// Request Flow: Client API GET -> StaffController.GetArchivedStaff() -> IStaffService.GetArchivedListAsync() -> Database.
        /// Validation Details: StaffQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Archive Users feature (the attribute of the action).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.GetArchivedListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of ArchivedStaffResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.ArchivedMembers)]
        [ActionName(ApiActionName.Parish.GetArchivedStaff)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Staff.GetArchivedStaffSummary, Description = ParishSwaggerOperationDocs.Staff.GetArchivedStaffDescription)]
        public async Task<IActionResult> GetArchivedStaff([FromQuery] StaffQueryDTO query)
        {
            return ApiResultArgs(await service.GetArchivedListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the signature of a staff member as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the signature on the Staff form; the browser never receives a file path.
        /// Request Flow: Client API GET -> StaffController.GetStaffSignature() -> IUserSignatureService.GetSignatureAsync() -> Database and file folder.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserSignatureService.GetSignatureAsync() with the parish scope.
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 400, 401, 404, 500.
        /// </remarks>
        /// <param name="id">The staff account identifier.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="404">No such account in the parish, or no signature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetStaffSignature)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Staff.GetStaffSignatureSummary, Description = ParishSwaggerOperationDocs.Staff.GetStaffSignatureDescription)]
        public async Task<IActionResult> GetStaffSignature([FromQuery] int id)
        {
            return ApiFileResultArgs(await signatureService.GetSignatureAsync(UserSignatureScope.Parish, id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a staff member of the parish with the sign-in account, the roles, the contact details and the photo.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST (multipart) -> StaffController.SaveStaff() -> IStaffService.AddStaffAsync() -> File folder and Database.
        /// Validation Details: StaffDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.AddStaffAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the optional photo.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish no longer exists.</response>
        /// <response code="409">The staff code or sign-in e-mail is already used.</response>
        /// <response code="422">A role the caller may not give, the address, the mission parish, a missing code or password.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveStaff)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Staff.SaveStaffSummary, Description = ParishSwaggerOperationDocs.Staff.SaveStaffDescription)]
        public async Task<IActionResult> SaveStaff([FromForm] StaffDTO input)
        {
            return ApiResultArgs(await service.AddStaffAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a staff member of the parish, with a new or removed photo.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form; an empty password keeps the current one.
        /// Request Flow: Client API PUT (multipart) -> StaffController.UpdateStaff() -> IStaffService.UpdateStaffAsync() -> File folder and Database.
        /// Validation Details: StaffUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.UpdateStaffAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier and the optional photo.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such staff member in the parish.</response>
        /// <response code="409">The sign-in e-mail is used by another account.</response>
        /// <response code="422">A role the caller may not give, the caller's own roles or status, an Admin account, the address or the mission parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateStaff)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Staff.UpdateStaffSummary, Description = ParishSwaggerOperationDocs.Staff.UpdateStaffDescription)]
        public async Task<IActionResult> UpdateStaff([FromForm] StaffUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateStaffAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Archives a staff member of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The archive action of the Staff grid; an archived staff member cannot sign in and is listed by Archive Users.
        /// Request Flow: Client API PUT -> StaffController.ArchiveStaff() -> IStaffService.ArchiveStaffAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.ArchiveStaffAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="id">The staff identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Archived.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such staff member in the parish.</response>
        /// <response code="422">The caller's own account, or an Admin account for a caller who is not Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.ArchiveStaff)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Staff.ArchiveStaffSummary, Description = ParishSwaggerOperationDocs.Staff.ArchiveStaffDescription)]
        public async Task<IActionResult> ArchiveStaff([FromQuery] int id)
        {
            return ApiResultArgs(await service.ArchiveStaffAsync(id), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Restores an archived staff member of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The restore action of the staff grid of Archive Users.
        /// Request Flow: Client API PUT -> StaffController.RestoreStaff() -> IStaffService.RestoreStaffAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Archive Users feature (the attribute of the action).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.RestoreStaffAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="id">The staff identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Restored.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such archived staff member in the parish.</response>
        /// <response code="422">An Admin account for a caller who is not Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(ParishFeature.ArchivedMembers)]
        [ActionName(ApiActionName.Parish.RestoreStaff)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Staff.RestoreStaffSummary, Description = ParishSwaggerOperationDocs.Staff.RestoreStaffDescription)]
        public async Task<IActionResult> RestoreStaff([FromQuery] int id)
        {
            return ApiResultArgs(await service.RestoreStaffAsync(id), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Uploads the signature of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: The signature upload of the Staff form.
        /// Request Flow: Client API PUT (multipart) -> StaffController.SaveStaffSignature() -> IUserSignatureService.SaveSignatureAsync() -> File folder and Database.
        /// Validation Details: UserSignatureDTOValidator runs before the action (PNG or JPEG by signature and extension, at most 1 MB); FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserSignatureService.SaveSignatureAsync() with the parish scope.
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 404, 500.
        /// </remarks>
        /// <param name="input">The staff account and the signature image.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Uploaded.</response>
        /// <response code="400">No image, too large, or not a PNG or JPEG.</response>
        /// <response code="404">No such account in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.SaveStaffSignature)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Staff.SaveStaffSignatureSummary, Description = ParishSwaggerOperationDocs.Staff.SaveStaffSignatureDescription)]
        public async Task<IActionResult> SaveStaffSignature([FromForm] UserSignatureDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            return ApiResultArgs(await signatureService.SaveSignatureAsync(UserSignatureScope.Parish, input.Id, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a staff member of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Staff grid; the sign-in account is deleted with the staff row.
        /// Request Flow: Client API DELETE -> StaffController.DeleteStaff() -> IStaffService.DeleteStaffAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.DeleteStaffAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="id">The staff identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such staff member in the parish.</response>
        /// <response code="422">The caller's own account, or an Admin account for a caller who is not Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteStaff)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Staff.DeleteStaffSummary, Description = ParishSwaggerOperationDocs.Staff.DeleteStaffDescription)]
        public async Task<IActionResult> DeleteStaff([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteStaffAsync(id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the signature of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove signature action of the Staff form.
        /// Request Flow: Client API DELETE -> StaffController.DeleteStaffSignature() -> IUserSignatureService.DeleteSignatureAsync() -> Database and file folder.
        /// Validation Details: None; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserSignatureService.DeleteSignatureAsync() with the parish scope.
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 404, 500.
        /// </remarks>
        /// <param name="id">The staff account identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="404">No such account in the parish, or no signature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteStaffSignature)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Staff.DeleteStaffSignatureSummary, Description = ParishSwaggerOperationDocs.Staff.DeleteStaffSignatureDescription)]
        public async Task<IActionResult> DeleteStaffSignature([FromQuery] int id)
        {
            return ApiResultArgs(await signatureService.DeleteSignatureAsync(UserSignatureScope.Parish, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
