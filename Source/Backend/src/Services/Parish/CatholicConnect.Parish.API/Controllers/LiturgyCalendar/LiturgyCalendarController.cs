namespace CatholicConnect.Parish.API.Controllers.LiturgyCalendar
{
    /// <summary>
    /// API controller for the liturgy calendar of the Parish microservice (menu "Liturgy Calendar", feature 58): the readings of the Acutis portal in a date
    /// range, read only (decision P46; the legacy controller was anonymous and returned every reading and every saint of another database).
    /// Service Responsibility:
    /// - ILiturgyCalendarService returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.LiturgyCalendar)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.LiturgyCalendar.ControllerDescription)]
    public class LiturgyCalendarController(ILiturgyCalendarService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the readings between two dates.
        /// </summary>
        /// <remarks>
        /// Purpose: The month view of the Liturgy Calendar page.
        /// Request Flow: Client API GET -> LiturgyCalendarController.GetLiturgyCalendar() -> ILiturgyCalendarService.GetCalendarAsync() -> Database.
        /// Validation Details: LiturgyCalendarQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ILiturgyCalendarService.GetCalendarAsync().
        /// Response Details: Standard ResultArgs holding the readings with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The first and the last day.</param>
        /// <returns>The readings.</returns>
        /// <response code="200">The readings.</response>
        /// <response code="400">The range is missing, reversed or longer than 62 days.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetLiturgyCalendar)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.LiturgyCalendar.GetLiturgyCalendarSummary, Description = ParishSwaggerOperationDocs.LiturgyCalendar.GetLiturgyCalendarDescription)]
        public async Task<IActionResult> GetLiturgyCalendar([FromQuery] LiturgyCalendarQueryDTO query)
        {
            return ApiResultArgs(await service.GetCalendarAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
