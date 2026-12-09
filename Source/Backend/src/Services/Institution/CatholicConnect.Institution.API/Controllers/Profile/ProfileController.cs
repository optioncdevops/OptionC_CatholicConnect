namespace CatholicConnect.Institution.API.Controllers.Profile
{
    /// <summary>
    /// API controller of My Profile of the Institution portal (decision IN20). Every action needs an Institution token for an institution and the My Profile right
    /// (FeatureAccessFilter); the account comes from the token, never from the request.
    /// Service Responsibility:
    /// - IProfileService reads and saves the signed-in account's names and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(InstitutionFeature.MyProfile)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Institution)]
    [SwaggerTag(InstitutionSwaggerOperationDocs.Profile.ControllerDescription)]
    public class ProfileController(IProfileService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the profile of the signed-in account in the institution of its token.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Profile page.
        /// Request Flow: Client API GET -> ProfileController.GetProfile() -> IProfileService.GetProfileAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the My Profile right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IProfileService.GetProfileAsync().
        /// Response Details: Standard ResultArgs holding a ProfileResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The profile.</returns>
        /// <response code="200">The profile.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on My Profile.</response>
        /// <response code="404">The account has no access row in the institution any more.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetProfile)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.Profile.GetProfileSummary, Description = InstitutionSwaggerOperationDocs.Profile.GetProfileDescription)]
        public async Task<IActionResult> GetProfile()
        {
            return ApiResultArgs(await service.GetProfileAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Updates the names of the signed-in account.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of My Profile.
        /// Request Flow: Client API PUT -> ProfileController.UpdateProfile() -> IProfileService.UpdateProfileAsync() -> Database.
        /// Validation Details: ProfileDTOValidator runs before the action; FeatureAccessFilter checks the My Profile right (Read/Write) first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IProfileService.UpdateProfileAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The first and last name.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No Read/Write right on My Profile.</response>
        /// <response code="404">The account was not found.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Institution.UpdateProfile)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.Profile.UpdateProfileSummary, Description = InstitutionSwaggerOperationDocs.Profile.UpdateProfileDescription)]
        public async Task<IActionResult> UpdateProfile([FromBody] ProfileDTO input)
        {
            return ApiResultArgs(await service.UpdateProfileAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
