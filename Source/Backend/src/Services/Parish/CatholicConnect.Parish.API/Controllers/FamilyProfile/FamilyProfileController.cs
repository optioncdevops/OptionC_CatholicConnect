namespace CatholicConnect.Parish.API.Controllers.FamilyProfile
{
    /// <summary>
    /// API controller for the Family Profile page of the Member Portal (menu "My Family", feature 301, phase 16 step B): the family of the member linked to the
    /// signed-in account, read only. The action needs the right on the feature (role 10 Member Read Only by default); it takes no identifier, so no other family
    /// can be asked for.
    /// Service Responsibility:
    /// - IFamilyProfileService returns ResultArgs; the parish and the account are the token's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.FamilyProfile)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.FamilyProfile.ControllerDescription)]
    public class FamilyProfileController(IFamilyProfileService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the signed-in member's own family with its members.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Family Profile page.
        /// Request Flow: Client API GET -> FamilyProfileController.GetMyFamilyProfile() -> IFamilyProfileService.GetOwnFamilyAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyProfileService.GetOwnFamilyAsync().
        /// Response Details: Standard ResultArgs holding a FamilyProfileResult with status 200, or 401, 403, 404 (the account is not linked to a member), 500.
        /// </remarks>
        /// <returns>The family profile.</returns>
        /// <response code="200">The family profile.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The account is not linked to a member of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyFamilyProfile)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyProfile.GetMyFamilyProfileSummary, Description = ParishSwaggerOperationDocs.FamilyProfile.GetMyFamilyProfileDescription)]
        public async Task<IActionResult> GetMyFamilyProfile()
        {
            return ApiResultArgs(await service.GetOwnFamilyAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
