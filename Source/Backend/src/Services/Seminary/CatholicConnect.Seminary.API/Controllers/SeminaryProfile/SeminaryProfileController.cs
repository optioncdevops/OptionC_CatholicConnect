namespace CatholicConnect.Seminary.API.Controllers.SeminaryProfile
{
    /// <summary>
    /// API controller of Administration > Seminary Profile (feature 11; URD 7.11). Every action needs a Seminary Portal token with an entered seminary and the right on the feature;
    /// a change also needs the Administration permission group.
    /// Service Responsibility:
    /// - ISeminaryProfileService applies the rules and returns ResultArgs; the seminary is always the one of the token.
    /// </summary>
    [Authorize]
    [FeatureAccess(SeminaryFeature.SeminaryProfile)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Seminary)]
    [SwaggerTag(SeminarySwaggerOperationDocs.SeminaryProfile.ControllerDescription)]
    public class SeminaryProfileController(ISeminaryProfileService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Seminary Profile page.
        /// Request Flow: Client API GET -> SeminaryProfileController.GetProfile() -> ISeminaryProfileService.GetAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Seminary Profile.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISeminaryProfileService.GetAsync().
        /// Response Details: Standard ResultArgs holding a SeminaryProfileResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The seminary.</returns>
        /// <response code="200">The seminary.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The seminary is not found.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetProfile)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.SeminaryProfile.GetProfileSummary, Description = SeminarySwaggerOperationDocs.SeminaryProfile.GetProfileDescription)]
        public async Task<IActionResult> GetProfile()
        {
            return ApiResultArgs(await service.GetAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Changes the details of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Seminary Profile > Save.
        /// Request Flow: Client API PUT -> SeminaryProfileController.UpdateProfile() -> ISeminaryProfileService.UpdateAsync() -> Database.
        /// Validation Details: SeminaryProfileDTOValidator runs before the action; FeatureAccessFilter checks Read/Write and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISeminaryProfileService.UpdateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The details.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The seminary was changed.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="409">The name is used by another active seminary.</response>
        /// <response code="422">The stages do not fit the type.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.SeminaryProfile, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.UpdateProfile)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.SeminaryProfile.UpdateProfileSummary, Description = SeminarySwaggerOperationDocs.SeminaryProfile.UpdateProfileDescription)]
        public async Task<IActionResult> UpdateProfile([FromBody] SeminaryProfileDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
