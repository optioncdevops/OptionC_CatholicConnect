namespace CatholicConnect.Diocese.API.Controllers.Activity
{
    /// <summary>
    /// The actions every activity controller shares. An activity belongs to a ministry (association, council, commission, community) or to a program, and the person who may work
    /// with it is the person who may work with its owner, so there is one thin controller per owner kind (AssociationActivityController, CouncilActivityController,
    /// CommissionActivityController, CommunityActivityController, ProgramActivityController), each carrying the FeatureAccess of its owner and naming its kind here. FeatureAccessFilter
    /// therefore checks the owner's own right on the server before any action runs, with no extra code in the service (decision D16).
    /// Service Responsibility:
    /// - IActivityService applies the business rules for the kind the derived controller names and returns ResultArgs; every action is limited to the user's diocese.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    public abstract class ActivityControllerBase(IActivityService service): BaseController
    {
        /// <summary>
        /// Gets the kind of owner the derived controller serves.
        /// </summary>
        protected abstract ActivityOwnerKind OwnerKind { get; }

        #region GET Methods

        /// <summary>
        /// Returns one page of the activities of one owner.
        /// </summary>
        /// <remarks>
        /// Purpose: The Activities tab list (server-side paging, search and sort).
        /// Request Flow: Client API GET -> activity controller GetActivities() -> IActivityService.GetActivityListAsync() -> Database.
        /// Validation Details: ActivityQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the owner's feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the controller's owner kind.
        /// Service Interaction: Calls IActivityService.GetActivityListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of ActivitySummaryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The owner and the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the owner's feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetActivities)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Activity.GetActivitiesSummary, Description = DioceseSwaggerOperationDocs.Activity.GetActivitiesDescription)]
        public async Task<IActionResult> GetActivities([FromQuery] ActivityQueryDTO query)
        {
            return ApiResultArgs(await service.GetActivityListAsync(OwnerKind, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one activity with its organizers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the activity form.
        /// Request Flow: Client API GET -> activity controller GetActivity() -> IActivityService.GetActivityByIdAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the owner's feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the controller's owner kind.
        /// Service Interaction: Calls IActivityService.GetActivityByIdAsync().
        /// Response Details: Standard ResultArgs holding an ActivityResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The activity identifier.</param>
        /// <returns>The activity.</returns>
        /// <response code="200">The activity.</response>
        /// <response code="403">No right on the owner's feature.</response>
        /// <response code="404">No such activity of this owner kind in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetActivity)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Activity.GetActivitySummary, Description = DioceseSwaggerOperationDocs.Activity.GetActivityDescription)]
        public async Task<IActionResult> GetActivity([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetActivityByIdAsync(OwnerKind, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the activity form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Headed By list and the date limits of the activity form.
        /// Request Flow: Client API GET -> activity controller GetActivityOptions() -> IActivityService.GetActivityOptionsAsync() -> Database.
        /// Validation Details: ActivityPersonQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the owner's feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the controller's owner kind.
        /// Service Interaction: Calls IActivityService.GetActivityOptionsAsync().
        /// Response Details: Standard ResultArgs holding an ActivityOptionsResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The owner, the search prefix and the number of rows.</param>
        /// <returns>The owner and the people.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the owner's feature.</response>
        /// <response code="404">No such owner of this kind in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetActivityOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Activity.GetActivityOptionsSummary, Description = DioceseSwaggerOperationDocs.Activity.GetActivityOptionsDescription)]
        public async Task<IActionResult> GetActivityOptions([FromQuery] ActivityPersonQueryDTO query)
        {
            return ApiResultArgs(await service.GetActivityOptionsAsync(OwnerKind, query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an activity to an owner.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Client API POST -> activity controller SaveActivity() -> IActivityService.AddActivityAsync() -> Database.
        /// Validation Details: ActivityDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the owner's feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the controller's owner kind.
        /// Service Interaction: Calls IActivityService.AddActivityAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The values of the new activity.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the owner's feature.</response>
        /// <response code="404">No such owner of this kind in the diocese.</response>
        /// <response code="409">The owner has an activity with the title on that day.</response>
        /// <response code="422">The owner is inactive, the start is before it was established, or an organizer is not allowed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveActivity)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Activity.SaveActivitySummary, Description = DioceseSwaggerOperationDocs.Activity.SaveActivityDescription)]
        public async Task<IActionResult> SaveActivity([FromBody] ActivityDTO input)
        {
            return ApiResultArgs(await service.AddActivityAsync(OwnerKind, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an activity and replaces its organizers.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> activity controller UpdateActivity() -> IActivityService.UpdateActivityAsync() -> Database.
        /// Validation Details: ActivityUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the owner's feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the controller's owner kind.
        /// Service Interaction: Calls IActivityService.UpdateActivityAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the owner's feature.</response>
        /// <response code="404">No such activity of this owner kind in the diocese.</response>
        /// <response code="409">The owner has another activity with the title on that day.</response>
        /// <response code="422">The owner is inactive, the start is before it was established, or an organizer is not allowed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateActivity)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Activity.UpdateActivitySummary, Description = DioceseSwaggerOperationDocs.Activity.UpdateActivityDescription)]
        public async Task<IActionResult> UpdateActivity([FromBody] ActivityUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateActivityAsync(OwnerKind, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an activity.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Activities tab.
        /// Request Flow: Client API DELETE -> activity controller DeleteActivity() -> IActivityService.DeleteActivityAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks Read/Write on the owner's feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the controller's owner kind.
        /// Service Interaction: Calls IActivityService.DeleteActivityAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="id">The activity identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the owner's feature.</response>
        /// <response code="404">No such activity of this owner kind in the diocese.</response>
        /// <response code="422">The owner is inactive: its activities cannot be changed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteActivity)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Activity.DeleteActivitySummary, Description = DioceseSwaggerOperationDocs.Activity.DeleteActivityDescription)]
        public async Task<IActionResult> DeleteActivity([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteActivityAsync(OwnerKind, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
