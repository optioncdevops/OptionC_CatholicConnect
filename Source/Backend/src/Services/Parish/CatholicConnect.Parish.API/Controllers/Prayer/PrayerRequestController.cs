namespace CatholicConnect.Parish.API.Controllers.Prayer
{
    /// <summary>
    /// API controller for the staff side of the prayer wall of the Parish microservice (menu "Prayer Requests", feature 130). Staff see every request of the parish
    /// with the real requester whatever its audience (prayer wall, prayer chain only, clergy only), hide, close or delete a request, mark a Mass intention and keep
    /// the prayer chain members. Read Only may read, Read/Write may also change. The member side is PrayerWallController. Nothing is e-mailed.
    /// Service Responsibility:
    /// - IPrayerRequestService applies the business rules and returns ResultArgs; the parish and the user are the token's.
    /// </summary>
    /// <param name="service">The prayer request service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.PrayerRequests)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.PrayerRequest.ControllerDescription)]
    public class PrayerRequestController(IPrayerRequestService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the prayer requests of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Prayer Requests list (server-side paging, search, sort and filters).
        /// Request Flow: Client API GET -> PrayerRequestController.GetPrayerRequests() -> IPrayerRequestService.GetListAsync() -> Database.
        /// Validation Details: PrayerRequestQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Prayer Requests.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPrayerRequestService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PrayerRequestListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on Prayer Requests.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetPrayerRequests)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.PrayerRequest.GetPrayerRequestsSummary, Description = ParishSwaggerOperationDocs.PrayerRequest.GetPrayerRequestsDescription)]
        public async Task<IActionResult> GetPrayerRequests([FromQuery] PrayerRequestQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one prayer request of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The view of a request.
        /// Request Flow: Client API GET -> PrayerRequestController.GetPrayerRequest() -> IPrayerRequestService.GetByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Prayer Requests.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPrayerRequestService.GetByIdAsync().
        /// Response Details: Standard ResultArgs holding a PrayerWallRequestResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The request identifier.</param>
        /// <returns>The request.</returns>
        /// <response code="200">The request.</response>
        /// <response code="403">No right on Prayer Requests.</response>
        /// <response code="404">No such request in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetPrayerRequest)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.PrayerRequest.GetPrayerRequestSummary, Description = ParishSwaggerOperationDocs.PrayerRequest.GetPrayerRequestDescription)]
        public async Task<IActionResult> GetPrayerRequest([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the prayer chain members.
        /// </summary>
        /// <remarks>
        /// Purpose: The prayer chain list.
        /// Request Flow: Client API GET -> PrayerRequestController.GetPrayerChainMembers() -> IPrayerRequestService.GetChainAsync() -> Database.
        /// Validation Details: PrayerChainQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Prayer Requests.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPrayerRequestService.GetChainAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PrayerChainMemberResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging and search.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on Prayer Requests.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetPrayerChainMembers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.PrayerRequest.GetPrayerChainMembersSummary, Description = ParishSwaggerOperationDocs.PrayerRequest.GetPrayerChainMembersDescription)]
        public async Task<IActionResult> GetPrayerChainMembers([FromQuery] PrayerChainQueryDTO query)
        {
            return ApiResultArgs(await service.GetChainAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a member to the prayer chain.
        /// </summary>
        /// <remarks>
        /// Purpose: The add action of the prayer chain list.
        /// Request Flow: Client API POST (JSON) -> PrayerRequestController.SavePrayerChainMember() -> IPrayerRequestService.AddChainMemberAsync() -> Database.
        /// Validation Details: PrayerChainMemberDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Prayer Requests.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPrayerRequestService.AddChainMemberAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The member.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on Prayer Requests.</response>
        /// <response code="409">The member is already in the chain.</response>
        /// <response code="422">The person is not a member of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SavePrayerChainMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.PrayerRequest.SavePrayerChainMemberSummary, Description = ParishSwaggerOperationDocs.PrayerRequest.SavePrayerChainMemberDescription)]
        public async Task<IActionResult> SavePrayerChainMember([FromBody] PrayerChainMemberDTO input)
        {
            return ApiResultArgs(await service.AddChainMemberAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Sets the status of a prayer request.
        /// </summary>
        /// <remarks>
        /// Purpose: Hide, close or reopen a request.
        /// Request Flow: Client API PUT (JSON) -> PrayerRequestController.UpdatePrayerRequestStatus() -> IPrayerRequestService.SetStatusAsync() -> Database.
        /// Validation Details: PrayerRequestStatusDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Prayer Requests.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPrayerRequestService.SetStatusAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The request and its new status.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on Prayer Requests.</response>
        /// <response code="404">No such request in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdatePrayerRequestStatus)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.PrayerRequest.UpdatePrayerRequestStatusSummary, Description = ParishSwaggerOperationDocs.PrayerRequest.UpdatePrayerRequestStatusDescription)]
        public async Task<IActionResult> UpdatePrayerRequestStatus([FromBody] PrayerRequestStatusDTO input)
        {
            return ApiResultArgs(await service.SetStatusAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Sets whether a prayer request is included in the Mass intentions.
        /// </summary>
        /// <remarks>
        /// Purpose: The Mass intention switch.
        /// Request Flow: Client API PUT (JSON) -> PrayerRequestController.SetPrayerRequestMassIntention() -> IPrayerRequestService.SetMassIntentionAsync() -> Database.
        /// Validation Details: PrayerRequestMassIntentionDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Prayer Requests.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPrayerRequestService.SetMassIntentionAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The request and the flag.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on Prayer Requests.</response>
        /// <response code="404">No such request in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.SetPrayerRequestMassIntention)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.PrayerRequest.SetPrayerRequestMassIntentionSummary, Description = ParishSwaggerOperationDocs.PrayerRequest.SetPrayerRequestMassIntentionDescription)]
        public async Task<IActionResult> SetPrayerRequestMassIntention([FromBody] PrayerRequestMassIntentionDTO input)
        {
            return ApiResultArgs(await service.SetMassIntentionAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a prayer request.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: Client API DELETE -> PrayerRequestController.DeletePrayerRequest() -> IPrayerRequestService.DeleteAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on Prayer Requests.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPrayerRequestService.DeleteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The request identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on Prayer Requests.</response>
        /// <response code="404">No such request in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeletePrayerRequest)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.PrayerRequest.DeletePrayerRequestSummary, Description = ParishSwaggerOperationDocs.PrayerRequest.DeletePrayerRequestDescription)]
        public async Task<IActionResult> DeletePrayerRequest([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAsync(id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes a member from the prayer chain.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of the prayer chain list.
        /// Request Flow: Client API DELETE -> PrayerRequestController.DeletePrayerChainMember() -> IPrayerRequestService.RemoveChainMemberAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on Prayer Requests.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPrayerRequestService.RemoveChainMemberAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The chain row identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="403">No Read/Write right on Prayer Requests.</response>
        /// <response code="404">No such chain row in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeletePrayerChainMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.PrayerRequest.DeletePrayerChainMemberSummary, Description = ParishSwaggerOperationDocs.PrayerRequest.DeletePrayerChainMemberDescription)]
        public async Task<IActionResult> DeletePrayerChainMember([FromQuery] int id)
        {
            return ApiResultArgs(await service.RemoveChainMemberAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
