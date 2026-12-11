namespace CatholicConnect.Institution.API.Controllers.Menu
{
    /// <summary>
    /// API controller of the menu of the Institution portal (decision IN9). Needs an Institution token for an institution; the menu is computed on the server from the role's rights
    /// and the access the Admin gave (no FeatureAccess attribute: every account may read its own menu).
    /// Service Responsibility:
    /// - IMenuService re-reads the account in its institution and returns the menu in ResultArgs.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Institution)]
    [SwaggerTag(InstitutionSwaggerOperationDocs.Menu.ControllerDescription)]
    public class MenuController(IMenuService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the menu of the signed-in account in the institution of its token.
        /// </summary>
        /// <remarks>
        /// Purpose: The sidebar of the portal.
        /// Request Flow: Client API GET -> MenuController.GetMenu() -> IMenuService.GetMenuAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMenuService.GetMenuAsync().
        /// Response Details: Standard ResultArgs holding the menu entries with status 200, or 401, 500.
        /// </remarks>
        /// <returns>The menu entries.</returns>
        /// <response code="200">The menu.</response>
        /// <response code="401">No valid Institution token, a choice token, the access was switched off, or the role changed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetMenu)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.Menu.GetMenuSummary, Description = InstitutionSwaggerOperationDocs.Menu.GetMenuDescription)]
        public async Task<IActionResult> GetMenu()
        {
            return ApiResultArgs(await service.GetMenuAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
