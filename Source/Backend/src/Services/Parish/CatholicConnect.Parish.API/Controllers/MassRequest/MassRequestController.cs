namespace CatholicConnect.Parish.API.Controllers.MassRequest
{
    /// <summary>
    /// API controller for the mass requests of the Parish microservice (menu "Mass Requests", feature 62, owner decision O7 of 2026-11-19). Staff list, add, edit,
    /// delete, approve and reject the requests of the parish; a parishioner of role 10 asks for a mass for the own member and sees, edits and deletes only the own
    /// requests (O6). Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change; the decisions are refused
    /// to role 10 by the service whatever the right (the legacy chose the view in the browser and approved on New Registrations without a rights check).
    /// Service Responsibility:
    /// - IMassRequestService applies the business rules and returns ResultArgs; the parish, the caller and the role are the token's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.MassRequests)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.MassRequest.ControllerDescription)]
    public class MassRequestController(IMassRequestService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the mass requests of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Mass Requests list (server-side paging, search, sort and filters).
        /// Request Flow: Client API GET -> MassRequestController.GetMassRequests() -> IMassRequestService.GetMassRequestsAsync() -> Database.
        /// Validation Details: MassRequestQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Mass Requests.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMassRequestService.GetMassRequestsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of MassRequestListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, the search, the sort and the filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on Mass Requests.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMassRequests)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MassRequest.GetMassRequestsSummary, Description = ParishSwaggerOperationDocs.MassRequest.GetMassRequestsDescription)]
        public async Task<IActionResult> GetMassRequests([FromQuery] MassRequestQueryDTO query)
        {
            return ApiResultArgs(await service.GetMassRequestsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one mass request of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form and the view of a request.
        /// Request Flow: Client API GET -> MassRequestController.GetMassRequest() -> IMassRequestService.GetMassRequestAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Mass Requests.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMassRequestService.GetMassRequestAsync().
        /// Response Details: Standard ResultArgs holding a MassRequestResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The identifier of the request.</param>
        /// <returns>The request.</returns>
        /// <response code="200">The request.</response>
        /// <response code="403">No right on Mass Requests.</response>
        /// <response code="404">No such request for the caller.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMassRequest)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MassRequest.GetMassRequestSummary, Description = ParishSwaggerOperationDocs.MassRequest.GetMassRequestDescription)]
        public async Task<IActionResult> GetMassRequest([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetMassRequestAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the mass request form.
        /// </summary>
        /// <remarks>
        /// Purpose: The church select, the member view flag and the own member of a parishioner.
        /// Request Flow: Client API GET -> MassRequestController.GetMassRequestOptions() -> IMassRequestService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Mass Requests.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMassRequestService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding a MassRequestOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The options.</returns>
        /// <response code="200">The options.</response>
        /// <response code="403">No right on Mass Requests.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMassRequestOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MassRequest.GetMassRequestOptionsSummary, Description = ParishSwaggerOperationDocs.MassRequest.GetMassRequestOptionsDescription)]
        public async Task<IActionResult> GetMassRequestOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the members a mass request can be made for.
        /// </summary>
        /// <remarks>
        /// Purpose: The member picker of the staff form (the legacy filter by family, member name or member code).
        /// Request Flow: Client API GET -> MassRequestController.SearchMassRequestMembers() -> IMassRequestService.SearchMembersAsync() -> Database.
        /// Validation Details: MassRequestMemberQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Mass Requests.
        /// Business Logic: None at the controller level; delegates to the service layer (role 10 is refused).
        /// Service Interaction: Calls IMassRequestService.SearchMembersAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of MassRequestMemberResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging and the search.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on Mass Requests, or a parishioner of role 10.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.SearchMassRequestMembers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MassRequest.SearchMassRequestMembersSummary, Description = ParishSwaggerOperationDocs.MassRequest.SearchMassRequestMembersDescription)]
        public async Task<IActionResult> SearchMassRequestMembers([FromQuery] MassRequestMemberQueryDTO query)
        {
            return ApiResultArgs(await service.SearchMembersAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a mass request.
        /// </summary>
        /// <remarks>
        /// Purpose: The add form (staff and parishioners).
        /// Request Flow: Client API POST -> MassRequestController.SaveMassRequest() -> IMassRequestService.AddMassRequestAsync() -> Database.
        /// Validation Details: MassRequestDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on Mass Requests.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMassRequestService.AddMassRequestAsync().
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The request.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on Mass Requests, or a parishioner who is not a member of the parish.</response>
        /// <response code="404">The church or the member is not of the parish.</response>
        /// <response code="409">The member already has a request for the first choice date.</response>
        /// <response code="422">The requester does not fit the kind, the dates are reversed, or there is no e-mail or mobile.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveMassRequest)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MassRequest.SaveMassRequestSummary, Description = ParishSwaggerOperationDocs.MassRequest.SaveMassRequestDescription)]
        public async Task<IActionResult> SaveMassRequest([FromBody] MassRequestDTO input)
        {
            return ApiResultArgs(await service.AddMassRequestAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a mass request while it is Requested.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: Client API PUT -> MassRequestController.UpdateMassRequest() -> IMassRequestService.UpdateMassRequestAsync() -> Database.
        /// Validation Details: MassRequestUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on Mass Requests.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMassRequestService.UpdateMassRequestAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The request and its identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on Mass Requests.</response>
        /// <response code="404">No such request for the caller.</response>
        /// <response code="409">Already decided, or a duplicate first choice date.</response>
        /// <response code="422">The requester does not fit the kind, the dates are reversed, or there is no e-mail or mobile.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateMassRequest)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MassRequest.UpdateMassRequestSummary, Description = ParishSwaggerOperationDocs.MassRequest.UpdateMassRequestDescription)]
        public async Task<IActionResult> UpdateMassRequest([FromBody] MassRequestUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateMassRequestAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Approves a mass request with the amount.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve dialog of the list.
        /// Request Flow: Client API PUT -> MassRequestController.ApproveMassRequest() -> IMassRequestService.ApproveMassRequestAsync() -> Database.
        /// Validation Details: MassRequestApproveDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on Mass Requests.
        /// Business Logic: None at the controller level; delegates to the service layer (role 10 is refused).
        /// Service Interaction: Calls IMassRequestService.ApproveMassRequestAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The request and the amount.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Approved.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on Mass Requests, or a parishioner of role 10.</response>
        /// <response code="404">No such request in the parish.</response>
        /// <response code="409">Already decided.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.ApproveMassRequest)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MassRequest.ApproveMassRequestSummary, Description = ParishSwaggerOperationDocs.MassRequest.ApproveMassRequestDescription)]
        public async Task<IActionResult> ApproveMassRequest([FromBody] MassRequestApproveDTO input)
        {
            return ApiResultArgs(await service.ApproveMassRequestAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Rejects a mass request with the reason.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reject dialog of the list.
        /// Request Flow: Client API PUT -> MassRequestController.RejectMassRequest() -> IMassRequestService.RejectMassRequestAsync() -> Database.
        /// Validation Details: MassRequestRejectDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on Mass Requests.
        /// Business Logic: None at the controller level; delegates to the service layer (role 10 is refused).
        /// Service Interaction: Calls IMassRequestService.RejectMassRequestAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The request and the reason.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Rejected.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on Mass Requests, or a parishioner of role 10.</response>
        /// <response code="404">No such request in the parish.</response>
        /// <response code="409">Already decided.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.RejectMassRequest)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MassRequest.RejectMassRequestSummary, Description = ParishSwaggerOperationDocs.MassRequest.RejectMassRequestDescription)]
        public async Task<IActionResult> RejectMassRequest([FromBody] MassRequestRejectDTO input)
        {
            return ApiResultArgs(await service.RejectMassRequestAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a mass request while it is Requested.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the list.
        /// Request Flow: Client API DELETE -> MassRequestController.DeleteMassRequest() -> IMassRequestService.DeleteMassRequestAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on Mass Requests.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMassRequestService.DeleteMassRequestAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The identifier of the request.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on Mass Requests.</response>
        /// <response code="404">No such request for the caller.</response>
        /// <response code="409">Already decided.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteMassRequest)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MassRequest.DeleteMassRequestSummary, Description = ParishSwaggerOperationDocs.MassRequest.DeleteMassRequestDescription)]
        public async Task<IActionResult> DeleteMassRequest([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteMassRequestAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
