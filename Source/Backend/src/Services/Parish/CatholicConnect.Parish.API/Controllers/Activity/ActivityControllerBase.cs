namespace CatholicConnect.Parish.API.Controllers.Activity
{
    /// <summary>
    /// The shared actions of the activity controllers of the Parish microservice (decision P44: the parent page's right governs its activities). Each derived
    /// controller fixes the parent kind and carries the menu feature of the parent page, so the right of that page is checked on the server.
    /// Service Responsibility:
    /// - IActivityService applies the business rules and returns ResultArgs; the parish and the user are the token's, the parent kind the controller's.
    /// </summary>
    /// <param name="service">The activity service.</param>
    /// <param name="kind">The parent kind of the derived controller.</param>
    public abstract class ActivityControllerBase(IActivityService service, ActivityParentKind kind): BaseController
    {
        /// <summary>Gets the activity service (also used by the calendar action of ActivityController).</summary>
        protected IActivityService Service { get; } = service;

        #region GET Methods

        /// <summary>
        /// Returns one page of the activities of one parent.
        /// </summary>
        /// <remarks>
        /// Purpose: The activities grid of the church or of one council, association, community, base community or program (server-side paging, search, sort).
        /// Request Flow: Client API GET -> {Kind}ActivityController.GetActivities() -> IActivityService.GetActivitiesAsync() -> Database.
        /// Validation Details: ActivityQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the parent page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IActivityService.GetActivitiesAsync() with the parent kind.
        /// Response Details: Standard ResultArgs holding a PagedResult of ActivityListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The parent, the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the parent page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetActivities)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Activity.GetActivitiesSummary, Description = ParishSwaggerOperationDocs.Activity.GetActivitiesDescription)]
        public async Task<IActionResult> GetActivities([FromQuery] ActivityQueryDTO query)
        {
            return ApiResultArgs(await Service.GetActivitiesAsync(kind, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one activity with its organisers.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: Client API GET -> {Kind}ActivityController.GetActivity() -> IActivityService.GetActivityAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the parent page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IActivityService.GetActivityAsync() with the parent kind.
        /// Response Details: Standard ResultArgs holding ActivityResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The activity identifier.</param>
        /// <returns>The activity.</returns>
        /// <response code="200">The activity.</response>
        /// <response code="403">No right on the parent page.</response>
        /// <response code="404">No such activity of the kind in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetActivity)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Activity.GetActivitySummary, Description = ParishSwaggerOperationDocs.Activity.GetActivityDescription)]
        public async Task<IActionResult> GetActivity([FromQuery] int id)
        {
            return ApiResultArgs(await Service.GetActivityAsync(kind, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the parent and the Headed By choices of the activity form.
        /// </summary>
        /// <remarks>
        /// Purpose: The form header and the Headed By select.
        /// Request Flow: Client API GET -> {Kind}ActivityController.GetActivityOptions() -> IActivityService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the parent page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IActivityService.GetOptionsAsync() with the parent kind.
        /// Response Details: Standard ResultArgs holding ActivityOptionsResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="parentId">The parent (none for the church).</param>
        /// <returns>The parent and the choices.</returns>
        /// <response code="200">The parent and the choices.</response>
        /// <response code="403">No right on the parent page.</response>
        /// <response code="404">No such parent of the kind in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetActivityOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Activity.GetActivityOptionsSummary, Description = ParishSwaggerOperationDocs.Activity.GetActivityOptionsDescription)]
        public async Task<IActionResult> GetActivityOptions([FromQuery] int? parentId)
        {
            return ApiResultArgs(await Service.GetOptionsAsync(kind, parentId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an activity.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Client API POST -> {Kind}ActivityController.SaveActivity() -> IActivityService.AddActivityAsync() -> Database.
        /// Validation Details: ActivityDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the parent page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IActivityService.AddActivityAsync() with the parent kind.
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the parent.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the parent page.</response>
        /// <response code="404">No such parent of the kind in the parish.</response>
        /// <response code="409">The title is used on the day, or the parent is inactive.</response>
        /// <response code="422">The start is before the establishment date, or an organiser does not belong to the parent.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveActivity)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Activity.SaveActivitySummary, Description = ParishSwaggerOperationDocs.Activity.SaveActivityDescription)]
        public async Task<IActionResult> SaveActivity([FromBody] ActivityDTO input)
        {
            return ApiResultArgs(await Service.AddActivityAsync(kind, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an activity.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> {Kind}ActivityController.UpdateActivity() -> IActivityService.UpdateActivityAsync() -> Database.
        /// Validation Details: ActivityUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the parent page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IActivityService.UpdateActivityAsync() with the parent kind.
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the parent page.</response>
        /// <response code="404">No such activity of the kind in the parish.</response>
        /// <response code="409">The title is used on the day, or the parent is inactive.</response>
        /// <response code="422">The start is before the establishment date, or an organiser does not belong to the parent.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateActivity)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Activity.UpdateActivitySummary, Description = ParishSwaggerOperationDocs.Activity.UpdateActivityDescription)]
        public async Task<IActionResult> UpdateActivity([FromBody] ActivityUpdateDTO input)
        {
            return ApiResultArgs(await Service.UpdateActivityAsync(kind, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an activity.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of an activities grid.
        /// Request Flow: Client API DELETE -> {Kind}ActivityController.DeleteActivity() -> IActivityService.DeleteActivityAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the parent page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IActivityService.DeleteActivityAsync() with the parent kind.
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The activity identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the parent page.</response>
        /// <response code="404">No such activity of the kind in the parish.</response>
        /// <response code="409">The parent is inactive.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteActivity)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Activity.DeleteActivitySummary, Description = ParishSwaggerOperationDocs.Activity.DeleteActivityDescription)]
        public async Task<IActionResult> DeleteActivity([FromQuery] int id)
        {
            return ApiResultArgs(await Service.DeleteActivityAsync(kind, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
