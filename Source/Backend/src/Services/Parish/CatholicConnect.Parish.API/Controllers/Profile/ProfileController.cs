namespace CatholicConnect.Parish.API.Controllers.Profile
{
    /// <summary>
    /// API controller for the My Profile page of the Parish microservice (the account menu's "Profile"): the signed-in user's own account, contact details
    /// and photo. Every action needs a signed-in user and acts on that user only; there is no menu feature and no right to check (any signed-in user owns a profile).
    /// Service Responsibility:
    /// - IUserSignatureService (DPCommon) reads, stores and removes the signed-in user's own signature (never for a Member), printed where the user signs a certificate.
    /// - IProfileService applies the business rules, stores the photo files and returns ResultArgs; the user is the signed-in one, never a value of the request.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Profile.ControllerDescription)]
    public class ProfileController(IProfileService service, IUserSignatureService signatureService): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the profile of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the My Profile page.
        /// Request Flow: Client API GET -> ProfileController.GetProfile() -> IProfileService.GetProfileAsync() -> Database.
        /// Validation Details: The token must carry a user.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IProfileService.GetProfileAsync().
        /// Response Details: Standard ResultArgs holding a ProfileResult with status 200, or 401, 404, 500.
        /// </remarks>
        /// <returns>The profile.</returns>
        /// <response code="200">The profile.</response>
        /// <response code="404">The user no longer exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetProfile)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Profile.GetProfileSummary, Description = ParishSwaggerOperationDocs.Profile.GetProfileDescription)]
        public async Task<IActionResult> GetProfile()
        {
            return ApiResultArgs(await service.GetProfileAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the countries and states of the Contact Details dialog.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Country and State selects.
        /// Request Flow: Client API GET -> ProfileController.GetOptions() -> IProfileService.GetOptionsAsync() -> Database.
        /// Validation Details: The token must carry a user.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IProfileService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding a ProfileOptionsResult with status 200, or 401, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The countries and states.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetProfileOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Profile.GetOptionsSummary, Description = ParishSwaggerOperationDocs.Profile.GetOptionsDescription)]
        public async Task<IActionResult> GetOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the photo of the signed-in user as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the photo on the My Profile page; the browser never receives a file path.
        /// Request Flow: Client API GET -> ProfileController.GetPhoto() -> IProfileService.GetPhotoAsync() -> Database and file folder.
        /// Validation Details: The token must carry a user.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IProfileService.GetPhotoAsync().
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 401, 404, 500.
        /// </remarks>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="404">No photo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetPhoto)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Profile.GetPhotoSummary, Description = ParishSwaggerOperationDocs.Profile.GetPhotoDescription)]
        public async Task<IActionResult> GetPhoto()
        {
            return ApiFileResultArgs(await service.GetPhotoAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the photo the page header shows for the signed-in user as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the uploaded photo next to the name in the header for every role; the browser never receives a file path.
        /// Request Flow: Client API GET -> ProfileController.GetAccountPhoto() -> IProfileService.GetAccountPhotoAsync() -> Database and file folder.
        /// Validation Details: The token must carry a user.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IProfileService.GetAccountPhotoAsync().
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 401, 404, 500.
        /// </remarks>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="404">No photo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetAccountPhoto)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Profile.GetAccountPhotoSummary, Description = ParishSwaggerOperationDocs.Profile.GetAccountPhotoDescription)]
        public async Task<IActionResult> GetAccountPhoto()
        {
            return ApiFileResultArgs(await service.GetAccountPhotoAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the signature of the signed-in user as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the signature on the My Profile page; the browser never receives a file path.
        /// Request Flow: Client API GET -> ProfileController.GetMySignature() -> IUserSignatureService.GetSignatureAsync() -> Database and file folder.
        /// Validation Details: The token must carry a user.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserSignatureService.GetSignatureAsync() with the own scope.
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="403">A Member has no signature.</response>
        /// <response code="404">No signature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMySignature)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Profile.GetMySignatureSummary, Description = ParishSwaggerOperationDocs.Profile.GetMySignatureDescription)]
        public async Task<IActionResult> GetMySignature()
        {
            return ApiFileResultArgs(await signatureService.GetSignatureAsync(UserSignatureScope.Own, (int)DefaultNumber.Zero), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Uploads the photo of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload of My Profile.
        /// Request Flow: Client API POST (multipart) -> ProfileController.UploadPhoto() -> IProfileService.UploadPhotoAsync() -> File folder and Database.
        /// Validation Details: ProfilePhotoDTOValidator runs before the action; the token must carry a user.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IProfileService.UploadPhotoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 404, 500.
        /// </remarks>
        /// <param name="input">The photo file.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">No photo, too large, or not a PNG or JPEG.</response>
        /// <response code="404">The user no longer exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.UploadPhoto)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Profile.UploadPhotoSummary, Description = ParishSwaggerOperationDocs.Profile.UploadPhotoDescription)]
        public async Task<IActionResult> UploadPhoto([FromForm] ProfilePhotoDTO input)
        {
            return ApiResultArgs(await service.UploadPhotoAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Uploads the signature of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The signature upload of My Profile.
        /// Request Flow: Client API POST (multipart) -> ProfileController.UploadMySignature() -> IUserSignatureService.SaveSignatureAsync() -> File folder and Database.
        /// Validation Details: UserSignatureImageDTOValidator runs before the action (PNG or JPEG by signature and extension, at most 1 MB); the token must carry a user.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserSignatureService.SaveSignatureAsync() with the own scope.
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The signature image.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Uploaded.</response>
        /// <response code="400">No image, too large, or not a PNG or JPEG.</response>
        /// <response code="403">A Member cannot have a signature.</response>
        /// <response code="404">The user no longer exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.UploadMySignature)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Profile.UploadMySignatureSummary, Description = ParishSwaggerOperationDocs.Profile.UploadMySignatureDescription)]
        public async Task<IActionResult> UploadMySignature([FromForm] UserSignatureImageDTO input)
        {
            return ApiResultArgs(await signatureService.SaveSignatureAsync(UserSignatureScope.Own, (int)DefaultNumber.Zero, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Mails a one-time code to the new sign-in e-mail of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Send OTP button of the Change Email dialog (Communication Center and My Profile).
        /// Request Flow: Client API POST -> ProfileController.SendEmailChangeCode() -> IProfileService.SendEmailChangeCodeAsync() -> Database and mail.
        /// Validation Details: SendEmailChangeCodeDTOValidator runs before the action; the token must carry a user.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IProfileService.SendEmailChangeCodeAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The new e-mail.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The code was mailed (or the mail service could not send it; the message says which).</response>
        /// <response code="400">The e-mail is invalid.</response>
        /// <response code="404">The user no longer exists.</response>
        /// <response code="409">Another account uses the e-mail.</response>
        /// <response code="422">The e-mail is already the user's, or a code was sent less than a minute ago.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SendEmailChangeCode)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Profile.SendEmailChangeCodeSummary, Description = ParishSwaggerOperationDocs.Profile.SendEmailChangeCodeDescription)]
        public async Task<IActionResult> SendEmailChangeCode([FromBody] SendEmailChangeCodeDTO input)
        {
            return ApiResultArgs(await service.SendEmailChangeCodeAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the contact details of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Contact Details dialog.
        /// Request Flow: Client API PUT -> ProfileController.UpdateContact() -> IProfileService.UpdateContactAsync() -> Database.
        /// Validation Details: ContactDTOValidator runs before the action; the token must carry a user.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IProfileService.UpdateContactAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The contact details.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="404">The user no longer exists.</response>
        /// <response code="422">A country or state is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateContact)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Profile.UpdateContactSummary, Description = ParishSwaggerOperationDocs.Profile.UpdateContactDescription)]
        public async Task<IActionResult> UpdateContact([FromBody] ContactDTO input)
        {
            return ApiResultArgs(await service.UpdateContactAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Saves only the mobile number of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Change Number dialog (Communication Center).
        /// Request Flow: Client API PUT -> ProfileController.UpdateMobile() -> IProfileService.UpdateMobileAsync() -> Database.
        /// Validation Details: MobileDTOValidator runs before the action; the token must carry a user.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IProfileService.UpdateMobileAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 404, 500.
        /// </remarks>
        /// <param name="input">The mobile number.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The number is invalid.</response>
        /// <response code="404">The user no longer exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateMobile)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Profile.UpdateMobileSummary, Description = ParishSwaggerOperationDocs.Profile.UpdateMobileDescription)]
        public async Task<IActionResult> UpdateMobile([FromBody] MobileDTO input)
        {
            return ApiResultArgs(await service.UpdateMobileAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Changes the sign-in e-mail of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Change Email dialog (Communication Center and My Profile).
        /// Request Flow: Client API PUT -> ProfileController.ChangeEmail() -> IProfileService.ChangeEmailAsync() -> Database.
        /// Validation Details: ChangeEmailDTOValidator runs before the action; the token must carry a user.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IProfileService.ChangeEmailAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The new e-mail and the code mailed to it.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Changed.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="404">The user no longer exists.</response>
        /// <response code="409">Another account uses the e-mail.</response>
        /// <response code="422">The code is expired, wrong, or too many wrong codes were tried.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.ChangeEmail)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Profile.ChangeEmailSummary, Description = ParishSwaggerOperationDocs.Profile.ChangeEmailDescription)]
        public async Task<IActionResult> ChangeEmail([FromBody] ChangeEmailDTO input)
        {
            return ApiResultArgs(await service.ChangeEmailAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the photo of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove photo action of My Profile.
        /// Request Flow: Client API DELETE -> ProfileController.RemovePhoto() -> IProfileService.RemovePhotoAsync() -> Database and file folder.
        /// Validation Details: The token must carry a user.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IProfileService.RemovePhotoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 404, 500.
        /// </remarks>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="404">No photo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.RemovePhoto)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Profile.RemovePhotoSummary, Description = ParishSwaggerOperationDocs.Profile.RemovePhotoDescription)]
        public async Task<IActionResult> RemovePhoto()
        {
            return ApiResultArgs(await service.RemovePhotoAsync(), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the signature of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove signature action of My Profile.
        /// Request Flow: Client API DELETE -> ProfileController.RemoveMySignature() -> IUserSignatureService.DeleteSignatureAsync() -> Database and file folder.
        /// Validation Details: The token must carry a user.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserSignatureService.DeleteSignatureAsync() with the own scope.
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="403">A Member has no signature.</response>
        /// <response code="404">No signature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.RemoveMySignature)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Profile.RemoveMySignatureSummary, Description = ParishSwaggerOperationDocs.Profile.RemoveMySignatureDescription)]
        public async Task<IActionResult> RemoveMySignature()
        {
            return ApiResultArgs(await signatureService.DeleteSignatureAsync(UserSignatureScope.Own, (int)DefaultNumber.Zero), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
