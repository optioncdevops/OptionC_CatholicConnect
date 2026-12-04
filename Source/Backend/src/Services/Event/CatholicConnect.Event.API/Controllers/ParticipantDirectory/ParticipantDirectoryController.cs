namespace CatholicConnect.Event.API.Controllers.ParticipantDirectory
{
    /// <summary>
    /// API controller for the participants of the signed-in user's organization: the self-registered accounts that booked one of its events (read only). Every action needs a signed-in
    /// user with a right on the Participants feature.
    /// Service Responsibility:
    /// - IParticipantDirectoryService returns ResultArgs; the organization is the signed-in user's, never a value of the request; a password is never returned.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.Participants)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.ParticipantDirectory.ControllerDescription)]
    public class ParticipantDirectoryController(IParticipantDirectoryService service): BaseController
    {
        /// <summary>
        /// Returns one page of the participants who booked an event of the organization.
        /// </summary>
        /// <remarks>
        /// Purpose: The Participants list.
        /// Request Flow: Client API GET -> ParticipantDirectoryController.GetParticipants() -> IParticipantDirectoryService.GetParticipantListAsync() -> Database.
        /// Validation Details: ParticipantDirectoryQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Participants feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParticipantDirectoryService.GetParticipantListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of ParticipantDirectoryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Participants feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetParticipants)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.ParticipantDirectory.GetParticipantsSummary, Description = EventSwaggerOperationDocs.ParticipantDirectory.GetParticipantsDescription)]
        public async Task<IActionResult> GetParticipants([FromQuery] ParticipantDirectoryQueryDTO query)
        {
            return ApiResultArgs(await service.GetParticipantListAsync(query), APIHttpType.HttpGet);
        }
    }
}
