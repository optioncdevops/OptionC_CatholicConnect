namespace CatholicConnect.Parish.API.Controllers.MemberProfile
{
    /// <summary>
    /// API controller for My Profile of a member in the Member Portal (script 885): the member linked to the signed-in account, the own mobile, e-mail and photo,
    /// and the photos of the family's members. Like ProfileController there is no menu feature (My Profile is the account menu's page); every action acts on
    /// the member linked to the token's account, and an account without a member answers 404. Changes are allowed while General Settings allows members to
    /// update their contact (AllowMemberContactUpdate), checked by the procedure.
    /// Service Responsibility:
    /// - IMemberProfileService applies the business rules, stores the photo files and returns ResultArgs; the member is never a value of the request (a photo
    ///   asked for by member must be of the caller's family).
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.MemberProfile.ControllerDescription)]
    public class MemberProfileController(IMemberProfileService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the member linked to the signed-in account and the members of the family.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill My Profile for a member.
        /// Request Flow: Client API GET -> MemberProfileController.GetMyMemberProfile() -> IMemberProfileService.GetOwnProfileAsync() -> Database.
        /// Validation Details: The token must carry a user.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberProfileService.GetOwnProfileAsync().
        /// Response Details: Standard ResultArgs holding a MemberProfileResult with status 200, or 401, 404 (the account is not linked to a member), 500.
        /// </remarks>
        /// <returns>The member profile.</returns>
        /// <response code="200">The member profile.</response>
        /// <response code="404">The account is not linked to a member of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyMemberProfile)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MemberProfile.GetMyMemberProfileSummary, Description = ParishSwaggerOperationDocs.MemberProfile.GetMyMemberProfileDescription)]
        public async Task<IActionResult> GetMyMemberProfile()
        {
            return ApiResultArgs(await service.GetOwnProfileAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the photo of the signed-in member or of a member of the same family as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the photos of My Profile and of the Family Members lists of the Member Portal; the browser never receives a file path.
        /// Request Flow: Client API GET -> MemberProfileController.GetMyMemberPhoto() -> IMemberProfileService.GetPhotoAsync() -> Database and file folder.
        /// Validation Details: The token must carry a user; a member of another family answers 404.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberProfileService.GetPhotoAsync().
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 401, 404, 500.
        /// </remarks>
        /// <param name="memberId">The member, or none for the signed-in member.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="404">No photo, or not a member of the family.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyMemberPhoto)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MemberProfile.GetMyMemberPhotoSummary, Description = ParishSwaggerOperationDocs.MemberProfile.GetMyMemberPhotoDescription)]
        public async Task<IActionResult> GetMyMemberPhoto([FromQuery] int? memberId)
        {
            return ApiFileResultArgs(await service.GetPhotoAsync(memberId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Uploads the photo of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload of My Profile for a member (the photo is never required).
        /// Request Flow: Client API POST (multipart) -> MemberProfileController.UploadMyMemberPhoto() -> IMemberProfileService.UploadPhotoAsync() -> File folder and Database.
        /// Validation Details: ProfilePhotoDTOValidator runs before the action (PNG or JPEG, at most 1 MB); the token must carry a user.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberProfileService.UploadPhotoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The photo file.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">No photo, too large, or not a PNG or JPEG.</response>
        /// <response code="403">General Settings does not allow members to update their contact.</response>
        /// <response code="404">The account is not linked to a member of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.UploadMyMemberPhoto)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MemberProfile.UploadMyMemberPhotoSummary, Description = ParishSwaggerOperationDocs.MemberProfile.UploadMyMemberPhotoDescription)]
        public async Task<IActionResult> UploadMyMemberPhoto([FromForm] ProfilePhotoDTO input)
        {
            return ApiResultArgs(await service.UploadPhotoAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the signed-in member's own mobile and e-mail.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Contact dialog of My Profile for a member.
        /// Request Flow: Client API PUT -> MemberProfileController.UpdateMyMemberContact() -> IMemberProfileService.UpdateOwnContactAsync() -> Database.
        /// Validation Details: MemberProfileContactDTOValidator runs before the action; the token must carry a user.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberProfileService.UpdateOwnContactAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The mobile and e-mail.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A field is not valid.</response>
        /// <response code="403">General Settings does not allow members to update their contact.</response>
        /// <response code="404">The account is not linked to a member of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateMyMemberContact)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MemberProfile.UpdateMyMemberContactSummary, Description = ParishSwaggerOperationDocs.MemberProfile.UpdateMyMemberContactDescription)]
        public async Task<IActionResult> UpdateMyMemberContact([FromBody] MemberProfileContactDTO input)
        {
            return ApiResultArgs(await service.UpdateOwnContactAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the photo of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove Photo action of My Profile for a member.
        /// Request Flow: Client API DELETE -> MemberProfileController.RemoveMyMemberPhoto() -> IMemberProfileService.RemovePhotoAsync() -> Database and file folder.
        /// Validation Details: The token must carry a user.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberProfileService.RemovePhotoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="403">General Settings does not allow members to update their contact.</response>
        /// <response code="404">No photo, or the account is not linked to a member of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.RemoveMyMemberPhoto)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MemberProfile.RemoveMyMemberPhotoSummary, Description = ParishSwaggerOperationDocs.MemberProfile.RemoveMyMemberPhotoDescription)]
        public async Task<IActionResult> RemoveMyMemberPhoto()
        {
            return ApiResultArgs(await service.RemovePhotoAsync(), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
