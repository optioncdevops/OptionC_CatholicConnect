namespace CatholicConnect.Parish.API.Controllers.Parish360
{
    /// <summary>
    /// API controller for the Parish 360 View of the Parish microservice (menu "Parish 360 View", feature 111, owner decision O5): a read-only summary of the
    /// signed-in parish. Every action needs a signed-in user with a right on the feature (reading is the only action, so Read Only is enough).
    /// Service Responsibility:
    /// - IParish360Service returns ResultArgs; the parish, the user and the role are the token's; the sections with names follow the role's rights.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Parish360View)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Parish360.ControllerDescription)]
    public class Parish360Controller(IParish360Service service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the Parish 360 View of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Parish 360 View page.
        /// Request Flow: Client API GET -> Parish360Controller.GetParish360() -> IParish360Service.GetParish360Async() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature (Read Only or Read/Write); there is no input.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParish360Service.GetParish360Async().
        /// Response Details: Standard ResultArgs holding a Parish360Result with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The 360 View.</returns>
        /// <response code="200">The 360 View.</response>
        /// <response code="401">No signed-in user.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish no longer exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetParish360)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Parish360.GetParish360Summary, Description = ParishSwaggerOperationDocs.Parish360.GetParish360Description)]
        public async Task<IActionResult> GetParish360()
        {
            return ApiResultArgs(await service.GetParish360Async(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
