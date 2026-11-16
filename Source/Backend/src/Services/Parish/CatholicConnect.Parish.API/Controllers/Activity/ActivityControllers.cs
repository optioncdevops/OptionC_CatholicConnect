namespace CatholicConnect.Parish.API.Controllers.Activity
{
    /// <summary>
    /// API controller for the church activities and the calendar of the Parish microservice (menu Activities, feature 98): the actions of ActivityControllerBase
    /// with the church kind, and the month calendar of the activities of every kind.
    /// </summary>
    /// <param name="service">The activity service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.Activities)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Activity.ChurchDescription)]
    public class ActivityController(IActivityService service): ActivityControllerBase(service, ActivityParentKind.Church)
    {
        /// <summary>
        /// Returns the activities of every kind of the parish in a date range.
        /// </summary>
        /// <remarks>
        /// Purpose: The month calendar of the Activities page.
        /// Request Flow: Client API GET -> ActivityController.GetActivityCalendar() -> IActivityService.GetCalendarAsync() -> Database.
        /// Validation Details: ActivityCalendarQueryDTOValidator runs before the action (at most 62 days); FeatureAccessFilter checks the right on Activities.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IActivityService.GetCalendarAsync().
        /// Response Details: Standard ResultArgs holding a list of ActivityCalendarResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The first and the last day.</param>
        /// <returns>The activities.</returns>
        /// <response code="200">The activities.</response>
        /// <response code="400">The range is invalid.</response>
        /// <response code="403">No right on Activities.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetActivityCalendar)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Activity.GetActivityCalendarSummary, Description = ParishSwaggerOperationDocs.Activity.GetActivityCalendarDescription)]
        public async Task<IActionResult> GetActivityCalendar([FromQuery] ActivityCalendarQueryDTO query)
        {
            return ApiResultArgs(await Service.GetCalendarAsync(query), APIHttpType.HttpGet);
        }
    }

    /// <summary>
    /// API controller for the activities of the councils (the Council page's right, feature 40): the actions of ActivityControllerBase with the council kind.
    /// </summary>
    /// <param name="service">The activity service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.Councils)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Activity.CouncilDescription)]
    public class CouncilActivityController(IActivityService service): ActivityControllerBase(service, ActivityParentKind.Council)
    {
    }

    /// <summary>
    /// API controller for the activities of the associations (the Associations page's right, feature 42): the actions of ActivityControllerBase with the
    /// association kind.
    /// </summary>
    /// <param name="service">The activity service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.Associations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Activity.AssociationDescription)]
    public class AssociationActivityController(IActivityService service): ActivityControllerBase(service, ActivityParentKind.Association)
    {
    }

    /// <summary>
    /// API controller for the activities of the communities (the Communities page's right, feature 43): the actions of ActivityControllerBase with the community
    /// kind.
    /// </summary>
    /// <param name="service">The activity service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.Communities)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Activity.CommunityDescription)]
    public class CommunityActivityController(IActivityService service): ActivityControllerBase(service, ActivityParentKind.Community)
    {
    }

    /// <summary>
    /// API controller for the activities of the base communities (the Base Community page's right, feature 44): the actions of ActivityControllerBase with the
    /// base community kind.
    /// </summary>
    /// <param name="service">The activity service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.BaseCommunities)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Activity.BaseCommunityDescription)]
    public class BaseCommunityActivityController(IActivityService service): ActivityControllerBase(service, ActivityParentKind.BaseCommunity)
    {
    }

    /// <summary>
    /// API controller for the activities of the programs (the Programs page's right, feature 106): the actions of ActivityControllerBase with the program kind.
    /// </summary>
    /// <param name="service">The activity service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.Programs)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Activity.ProgramDescription)]
    public class ProgramActivityController(IActivityService service): ActivityControllerBase(service, ActivityParentKind.Program)
    {
    }
}
