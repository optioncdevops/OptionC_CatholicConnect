namespace CatholicConnect.Donor.API.Controllers.Profile
{
    /// <summary>
    /// API controller for the signed-in user's own profile (My Profile of a Donor or an Admin). The account is always the one of the token,
    /// never an id from the request; the role is re-checked on the server by DonorRoleAccessFilter.
    /// Service Responsibility:
    /// - IProfileService reads and saves the profile, stores and serves the photo, and returns ResultArgs.
    /// </summary>
    [Authorize]
    [DonorRoleAccess(DonorRole.Admin, DonorRole.Donor)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.Profile.ControllerDescription)]
    public class ProfileController(IProfileService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the signed-in user's profile and history.
        /// </summary>
        /// <remarks>
        /// Purpose: My Profile.
        /// Request Flow: Client API GET -> ProfileController.Get() -> IProfileService.GetAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IProfileService.GetAsync().
        /// Response Details: Standard ResultArgs holding a DonorProfileResult with status 200, 401, 403, 404 or 500.
        /// </remarks>
        /// <returns>The profile.</returns>
        /// <response code="200">The profile.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin or a Donor.</response>
        /// <response code="404">The account is deleted.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.Get)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Profile.GetSummary, Description = DonorSwaggerOperationDocs.Profile.GetDescription)]
        public async Task<IActionResult> Get()
        {
            return ApiResultArgs(await service.GetAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the signed-in user's photo as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the photo on My Profile; the browser never receives a path.
        /// Request Flow: Client API GET -> ProfileController.GetPhoto() -> IProfileService.GetPhotoAsync() -> Database and file folder.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IProfileService.GetPhotoAsync().
        /// Response Details: The image file with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The image file.</returns>
        /// <response code="200">The image file.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin or a Donor.</response>
        /// <response code="404">No photo, or the file is missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetPhoto)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Profile.GetPhotoSummary, Description = DonorSwaggerOperationDocs.Profile.GetPhotoDescription)]
        public async Task<IActionResult> GetPhoto()
        {
            return ApiFileResultArgs(await service.GetPhotoAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores the signed-in user's photo.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload of My Profile.
        /// Request Flow: Client API POST (multipart) -> ProfileController.UploadPhoto() -> IProfileService.UploadPhotoAsync() -> File folder and Database.
        /// Validation Details: ImageUploadDTOValidator runs before the action (PNG, JPG or GIF by extension and content, at most 1 MB).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IProfileService.UploadPhotoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The form field file.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">No file, too large, or not a PNG, JPG or GIF.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin or a Donor.</response>
        /// <response code="404">The account is deleted.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.UploadPhoto)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Profile.UploadPhotoSummary, Description = DonorSwaggerOperationDocs.Profile.UploadPhotoDescription)]
        public async Task<IActionResult> UploadPhoto([FromForm] ImageUploadDTO input)
        {
            return ApiResultArgs(await service.UploadPhotoAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the signed-in user's profile.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of My Profile.
        /// Request Flow: Client API PUT -> ProfileController.Update() -> IProfileService.UpdateAsync() -> Database.
        /// Validation Details: ProfileDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IProfileService.UpdateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The profile.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin or a Donor.</response>
        /// <response code="404">The account is deleted.</response>
        /// <response code="422">A state or country is not in the look-up lists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Donor.Update)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Profile.UpdateSummary, Description = DonorSwaggerOperationDocs.Profile.UpdateDescription)]
        public async Task<IActionResult> Update([FromBody] ProfileDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
