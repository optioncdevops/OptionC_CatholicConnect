namespace CatholicConnect.Diocese.API.Controllers.Staff
{
    /// <summary>
    /// API controller for the staff of the signed-in user's diocese in the Diocese microservice (menu "Members" > "Staff Details").
    /// Service Responsibility:
    /// - IUserSignatureService (DPCommon) reads, stores and removes the signature of an account of the signed-in user's diocese (never a Member).
    /// - IStaffService applies the business rules and returns ResultArgs; every action is limited to the user's diocese.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Staff)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Staff.ControllerDescription)]
    public class StaffController(IStaffService service, IUserSignatureService signatureService): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's staff directory: every diocese-portal account (the administrator and the staff) with the role.
        /// </summary>
        /// <remarks>
        /// Purpose: The Staff Details list (server-side paging, search and sort).
        /// Request Flow: Client API GET -> StaffController.GetStaffMembers() -> IStaffService.GetStaffListAsync() -> Database.
        /// Validation Details: StaffQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.GetStaffListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of StaffSummaryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetStaffMembers)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Staff.GetStaffMembersSummary, Description = DioceseSwaggerOperationDocs.Staff.GetStaffMembersDescription)]
        public async Task<IActionResult> GetStaffMembers([FromQuery] StaffQueryDTO query)
        {
            return ApiResultArgs(await service.GetStaffListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one staff member of the diocese with the role ids.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Staff form.
        /// Request Flow: Client API GET -> StaffController.GetStaff() -> IStaffService.GetStaffByIdAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.GetStaffByIdAsync().
        /// Response Details: Standard ResultArgs holding a StaffDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The account id of the staff member.</param>
        /// <returns>The staff member.</returns>
        /// <response code="200">The staff member.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such staff member in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetStaff)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Staff.GetStaffSummary, Description = DioceseSwaggerOperationDocs.Staff.GetStaffDescription)]
        public async Task<IActionResult> GetStaff([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetStaffByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the Add and Edit Staff form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the form.
        /// Request Flow: Client API GET -> StaffController.GetStaffOptions() -> IStaffService.GetStaffOptionsAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.GetStaffOptionsAsync().
        /// Response Details: Standard ResultArgs holding a StaffOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The form lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetStaffOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Staff.GetStaffOptionsSummary, Description = DioceseSwaggerOperationDocs.Staff.GetStaffOptionsDescription)]
        public async Task<IActionResult> GetStaffOptions()
        {
            return ApiResultArgs(await service.GetStaffOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the photo of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the photo on the form.
        /// Request Flow: Client API GET -> StaffController.GetStaffPhoto() -> IStaffService.GetPhotoAsync() -> Database and file folder.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.GetPhotoAsync().
        /// Response Details: The image file with status 200, or ResultArgs with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The account id of the staff member.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The photo.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such staff member, or no photo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetStaffPhoto)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Staff.GetStaffPhotoSummary, Description = DioceseSwaggerOperationDocs.Staff.GetStaffPhotoDescription)]
        public async Task<IActionResult> GetStaffPhoto([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetPhotoAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the signature of a staff member as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the signature on the Staff form; the browser never receives a file path.
        /// Request Flow: Client API GET -> StaffController.GetStaffSignature() -> IUserSignatureService.GetSignatureAsync() -> Database and file folder.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserSignatureService.GetSignatureAsync() with the diocese scope.
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 400, 401, 404, 500.
        /// </remarks>
        /// <param name="id">The staff account identifier.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="404">No such account in the diocese, or no signature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetStaffSignature)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Staff.GetStaffSignatureSummary, Description = DioceseSwaggerOperationDocs.Staff.GetStaffSignatureDescription)]
        public async Task<IActionResult> GetStaffSignature([FromQuery] int id)
        {
            return ApiFileResultArgs(await signatureService.GetSignatureAsync(UserSignatureScope.Diocese, id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a staff member to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save of the Add Staff form.
        /// Request Flow: Client API POST -> StaffController.SaveStaff() -> IStaffService.AddStaffAsync() -> Database.
        /// Validation Details: StaffDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.AddStaffAsync().
        /// Response Details: Standard ResultArgs with status 201 and the new id, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The staff member to add.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Saved; the body holds the new id.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No write right on the feature.</response>
        /// <response code="409">The login e-mail, the contact e-mail or the code already exists.</response>
        /// <response code="422">A role, the parish or the state is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveStaff)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Staff.SaveStaffSummary, Description = DioceseSwaggerOperationDocs.Staff.SaveStaffDescription)]
        public async Task<IActionResult> SaveStaff([FromBody] StaffDTO input)
        {
            return ApiResultArgs(await service.AddStaffAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a staff member of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save of the Edit Staff form.
        /// Request Flow: Client API PUT -> StaffController.UpdateStaff() -> IStaffService.UpdateStaffAsync() -> Database.
        /// Validation Details: StaffUpdateDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.UpdateStaffAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The staff member to update.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No write right on the feature.</response>
        /// <response code="404">No such staff member in the diocese.</response>
        /// <response code="409">A duplicate e-mail, or the caller's own account.</response>
        /// <response code="422">A role, the parish or the state is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateStaff)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Staff.UpdateStaffSummary, Description = DioceseSwaggerOperationDocs.Staff.UpdateStaffDescription)]
        public async Task<IActionResult> UpdateStaff([FromBody] StaffUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateStaffAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Stores the photo of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload on the form.
        /// Request Flow: Client API PUT (multipart) -> StaffController.SaveStaffPhoto() -> IStaffService.SavePhotoAsync() -> File folder and Database.
        /// Validation Details: StaffPhotoDTOValidator runs before the action (PNG or JPEG, at most 1 MB); FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.SavePhotoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The staff member and the image.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Stored.</response>
        /// <response code="400">No image, a wrong type, or too large.</response>
        /// <response code="403">No write right on the feature.</response>
        /// <response code="404">No such staff member in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.SaveStaffPhoto)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Staff.SaveStaffPhotoSummary, Description = DioceseSwaggerOperationDocs.Staff.SaveStaffPhotoDescription)]
        public async Task<IActionResult> SaveStaffPhoto([FromForm] StaffPhotoDTO input)
        {
            return ApiResultArgs(await service.SavePhotoAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Uploads the signature of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: The signature upload of the Staff form.
        /// Request Flow: Client API PUT (multipart) -> StaffController.SaveStaffSignature() -> IUserSignatureService.SaveSignatureAsync() -> File folder and Database.
        /// Validation Details: UserSignatureDTOValidator runs before the action (PNG or JPEG by signature and extension, at most 1 MB); FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserSignatureService.SaveSignatureAsync() with the diocese scope.
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 404, 500.
        /// </remarks>
        /// <param name="input">The staff account and the signature image.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Uploaded.</response>
        /// <response code="400">No image, too large, or not a PNG or JPEG.</response>
        /// <response code="404">No such account in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.SaveStaffSignature)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Staff.SaveStaffSignatureSummary, Description = DioceseSwaggerOperationDocs.Staff.SaveStaffSignatureDescription)]
        public async Task<IActionResult> SaveStaffSignature([FromForm] UserSignatureDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            return ApiResultArgs(await signatureService.SaveSignatureAsync(UserSignatureScope.Diocese, input.Id, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a staff member of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete of the Staff Details list.
        /// Request Flow: Client API DELETE -> StaffController.DeleteStaff() -> IStaffService.DeleteStaffAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.DeleteStaffAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The account id of the staff member.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No write right on the feature.</response>
        /// <response code="404">No such staff member in the diocese.</response>
        /// <response code="409">The caller's own account cannot be deleted.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteStaff)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Staff.DeleteStaffSummary, Description = DioceseSwaggerOperationDocs.Staff.DeleteStaffDescription)]
        public async Task<IActionResult> DeleteStaff([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteStaffAsync(id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the photo of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo delete on the form.
        /// Request Flow: Client API DELETE -> StaffController.DeleteStaffPhoto() -> IStaffService.DeletePhotoAsync() -> Database and file folder.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffService.DeletePhotoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The account id of the staff member.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="403">No write right on the feature.</response>
        /// <response code="404">No such staff member, or no photo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteStaffPhoto)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Staff.DeleteStaffPhotoSummary, Description = DioceseSwaggerOperationDocs.Staff.DeleteStaffPhotoDescription)]
        public async Task<IActionResult> DeleteStaffPhoto([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeletePhotoAsync(id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the signature of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove signature action of the Staff form.
        /// Request Flow: Client API DELETE -> StaffController.DeleteStaffSignature() -> IUserSignatureService.DeleteSignatureAsync() -> Database and file folder.
        /// Validation Details: None; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserSignatureService.DeleteSignatureAsync() with the diocese scope.
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 404, 500.
        /// </remarks>
        /// <param name="id">The staff account identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="404">No such account in the diocese, or no signature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteStaffSignature)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Staff.DeleteStaffSignatureSummary, Description = DioceseSwaggerOperationDocs.Staff.DeleteStaffSignatureDescription)]
        public async Task<IActionResult> DeleteStaffSignature([FromQuery] int id)
        {
            return ApiResultArgs(await signatureService.DeleteSignatureAsync(UserSignatureScope.Diocese, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
