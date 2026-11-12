namespace CatholicConnect.Parish.API.Controllers.ChurchProfile
{
    /// <summary>
    /// API controller for the Diocese and Vicariate pages of the Parish microservice (menu features "Diocese" and "Vicariate" of the Parish Profile section),
    /// read only: the diocese and the vicariate the signed-in user's parish belongs to. Each action carries its own feature right (Read Only or Read/Write may read).
    /// Service Responsibility:
    /// - IChurchProfileService returns ResultArgs; the parish is the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.ChurchProfile.ControllerDescription)]
    public class ChurchProfileController(IChurchProfileService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the diocese of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Diocese page.
        /// Request Flow: Client API GET -> ChurchProfileController.GetDiocese() -> IChurchProfileService.GetDioceseAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Diocese feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IChurchProfileService.GetDioceseAsync().
        /// Response Details: Standard ResultArgs holding a DioceseProfileResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The diocese.</returns>
        /// <response code="200">The diocese.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish no longer exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.Diocese)]
        [ActionName(ApiActionName.Parish.GetDiocese)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ChurchProfile.GetDioceseSummary, Description = ParishSwaggerOperationDocs.ChurchProfile.GetDioceseDescription)]
        public async Task<IActionResult> GetDiocese()
        {
            return ApiResultArgs(await service.GetDioceseAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the vicariate of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Vicariate page.
        /// Request Flow: Client API GET -> ChurchProfileController.GetVicariate() -> IChurchProfileService.GetVicariateAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Vicariate feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IChurchProfileService.GetVicariateAsync().
        /// Response Details: Standard ResultArgs holding a VicariateProfileResult with status 200, or 401, 403, 404 (no vicariate), 500.
        /// </remarks>
        /// <returns>The vicariate.</returns>
        /// <response code="200">The vicariate.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish has no vicariate.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.Vicariate)]
        [ActionName(ApiActionName.Parish.GetVicariate)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ChurchProfile.GetVicariateSummary, Description = ParishSwaggerOperationDocs.ChurchProfile.GetVicariateDescription)]
        public async Task<IActionResult> GetVicariate()
        {
            return ApiResultArgs(await service.GetVicariateAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
