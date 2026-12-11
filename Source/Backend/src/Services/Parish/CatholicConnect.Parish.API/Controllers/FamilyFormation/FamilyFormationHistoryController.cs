namespace CatholicConnect.Parish.API.Controllers.FamilyFormation
{
    /// <summary>
    /// API controller of the Family Formation section of the Family History page (Families, menu feature 5, script 857, phase 16 step F): every formation a family was
    /// a previous family or the new family of. Every action needs a signed-in user with the right on Families; a Member (role 10) is refused by the service.
    /// Service Responsibility:
    /// - IFamilyFormationService applies the business rules and returns ResultArgs; the parish, the user and the role are the signed-in user's, never values of the
    ///   request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Families)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.FamilyFormationHistory.ControllerDescription)]
    public class FamilyFormationHistoryController(IFamilyFormationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the formations a family of the parish was a previous family or the new family of.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Family Formation section of the Family History page.
        /// Request Flow: Client API GET -> FamilyFormationHistoryController.GetFamilyFormationHistory() -> IFamilyFormationService.GetFamilyFormationsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyFormationService.GetFamilyFormationsAsync().
        /// Response Details: Standard ResultArgs holding a list of FamilyFormationListResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="familyId">The family.</param>
        /// <returns>The formations.</returns>
        /// <response code="200">The formations.</response>
        /// <response code="403">No right on the feature, or a Member.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFamilyFormationHistory)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyFormationHistory.GetFamilyFormationHistorySummary, Description = ParishSwaggerOperationDocs.FamilyFormationHistory.GetFamilyFormationHistoryDescription)]
        public async Task<IActionResult> GetFamilyFormationHistory([FromQuery] int familyId)
        {
            return ApiResultArgs(await service.GetFamilyFormationsAsync(familyId), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
