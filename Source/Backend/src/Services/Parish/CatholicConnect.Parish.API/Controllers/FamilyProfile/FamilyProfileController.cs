namespace CatholicConnect.Parish.API.Controllers.FamilyProfile
{
    /// <summary>
    /// API controller for the Family Profile page of the Member Portal (menu "My Family", feature 301, phase 16 step B): the family of the member linked to the
    /// signed-in account; its Head of Family updates the phone, e-mail and addresses while General Settings allows it (script 860). The actions need the right on
    /// the feature (role 10 Member Read Only by default, enough for the update); they take no family identifier, so no other family can be asked for.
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

        #region PUT Methods

        /// <summary>
        /// Saves the home phone, e-mail and addresses of the signed-in member's family.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Family Info dialog of the Family Profile.
        /// Request Flow: Client API PUT -> FamilyProfileController.UpdateMyFamily() -> IFamilyProfileService.UpdateOwnFamilyAsync() -> Database.
        /// Validation Details: FamilyProfileUpdateDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature, read is enough (the
        /// Member role holds Read Only; the procedure allows the change only to the Head of Family while General Settings allows it).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyProfileService.UpdateOwnFamilyAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The home phone, e-mail and addresses.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A field is not valid.</response>
        /// <response code="403">No right on the feature, not allowed by General Settings, or not the Head of Family.</response>
        /// <response code="404">The account is not linked to a member of the parish.</response>
        /// <response code="409">The e-mail may not be used (one neutral message: another family's, or another user's sign-in e-mail).</response>
        /// <response code="422">A state is not valid for its country or is missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(ParishFeature.FamilyProfile, ReadIsEnough = true)]
        [ActionName(ApiActionName.Parish.UpdateMyFamily)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyProfile.UpdateMyFamilySummary, Description = ParishSwaggerOperationDocs.FamilyProfile.UpdateMyFamilyDescription)]
        public async Task<IActionResult> UpdateMyFamily([FromBody] FamilyProfileUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateOwnFamilyAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
