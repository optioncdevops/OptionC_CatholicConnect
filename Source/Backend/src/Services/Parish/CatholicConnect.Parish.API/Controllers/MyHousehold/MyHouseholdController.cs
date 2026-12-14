namespace CatholicConnect.Parish.API.Controllers.MyHousehold
{
    /// <summary>
    /// API controller of the household information of the Member Portal of the Parish microservice (script 882): the household of the signed-in member's family
    /// (the Household card of the Family Profile, right on feature 301 Family Profile) and the families of the household with their members (the My Household
    /// page, menu feature 313, which only the Head of Household passes). Read only; no action takes a household or family identifier.
    /// Service Responsibility:
    /// - IMyHouseholdService returns ResultArgs; the parish and the user are the token's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.MyHousehold)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.MyHousehold.ControllerDescription)]
    public class MyHouseholdController(IMyHouseholdService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the household of the signed-in member's family.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Household card of the Family Profile.
        /// Request Flow: Client API GET -> MyHouseholdController.GetMyHousehold() -> IMyHouseholdService.GetMyHouseholdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on feature 301 Family Profile (the action-level attribute wins over the controller's 313), so
        /// every member who sees the Family Profile sees the household.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMyHouseholdService.GetMyHouseholdAsync().
        /// Response Details: Standard ResultArgs holding a MyHouseholdResult (or no data) with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The household, or no data.</returns>
        /// <response code="200">The household, or no data when the family is in no household.</response>
        /// <response code="403">No right on the Family Profile.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.FamilyProfile)]
        [ActionName(ApiActionName.Parish.GetMyHousehold)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MyHousehold.GetMyHouseholdSummary, Description = ParishSwaggerOperationDocs.MyHousehold.GetMyHouseholdDescription)]
        public async Task<IActionResult> GetMyHousehold()
        {
            return ApiResultArgs(await service.GetMyHouseholdAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the families of the household and their members, for the Head of Household.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the My Household page.
        /// Request Flow: Client API GET -> MyHouseholdController.GetMyHouseholdFamilies() -> IMyHouseholdService.GetMyHouseholdFamiliesAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on feature 313 My Household, which Parish.usp_ModuleRight_GetAccess denies to a member who is
        /// not the Head of Household.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMyHouseholdService.GetMyHouseholdFamiliesAsync().
        /// Response Details: Standard ResultArgs holding a MyHouseholdFamiliesResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The families and the members.</returns>
        /// <response code="200">The families and the members.</response>
        /// <response code="403">No right on the feature, or not the Head of Household.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyHouseholdFamilies)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MyHousehold.GetMyHouseholdFamiliesSummary, Description = ParishSwaggerOperationDocs.MyHousehold.GetMyHouseholdFamiliesDescription)]
        public async Task<IActionResult> GetMyHouseholdFamilies()
        {
            return ApiResultArgs(await service.GetMyHouseholdFamiliesAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
