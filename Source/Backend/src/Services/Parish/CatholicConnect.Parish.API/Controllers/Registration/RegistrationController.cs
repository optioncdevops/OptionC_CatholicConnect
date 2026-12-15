namespace CatholicConnect.Parish.API.Controllers.Registration
{
    /// <summary>
    /// API controller for the online registrations of the parish on New Registrations: the list, the detail, the approval (the family or the member is created),
    /// the rejection, the registration link and its switch, and the family picker of a member registration.
    /// Service Responsibility:
    /// - IRegistrationService applies the business rules and returns ResultArgs; the parish and the decider are the token's (the legacy staff endpoints were
    ///   anonymous and took the approver from the request).
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.NewRegistrations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Registration.ControllerDescription)]
    public class RegistrationController(IRegistrationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the online registrations of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Family Requests and Member Requests tabs of New Registrations (server-side paging, search, sort and filters).
        /// Request Flow: Client API GET -> RegistrationController.GetRegistrations() -> IRegistrationService.GetRegistrationsAsync() -> Database.
        /// Validation Details: RegistrationQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on New Registrations.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRegistrationService.GetRegistrationsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of RegistrationListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, the search, the sort and the filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on New Registrations.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetRegistrations)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Registration.GetRegistrationsSummary, Description = ParishSwaggerOperationDocs.Registration.GetRegistrationsDescription)]
        public async Task<IActionResult> GetRegistrations([FromQuery] RegistrationQueryDTO query)
        {
            return ApiResultArgs(await service.GetRegistrationsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one registration of the parish with its people.
        /// </summary>
        /// <remarks>
        /// Purpose: The View dialog of a registration.
        /// Request Flow: Client API GET -> RegistrationController.GetRegistration() -> IRegistrationService.GetRegistrationAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on New Registrations; a registration of another parish is not found.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRegistrationService.GetRegistrationAsync().
        /// Response Details: Standard ResultArgs holding RegistrationDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The registration identifier.</param>
        /// <returns>The registration and its people.</returns>
        /// <response code="200">The registration.</response>
        /// <response code="403">No right on New Registrations.</response>
        /// <response code="404">No such registration in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetRegistration)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Registration.GetRegistrationSummary, Description = ParishSwaggerOperationDocs.Registration.GetRegistrationDescription)]
        public async Task<IActionResult> GetRegistration([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetRegistrationAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the registration key of the parish and whether registration is open.
        /// </summary>
        /// <remarks>
        /// Purpose: The registration link shown on New Registrations (the legacy showed it on General Settings with the encrypted parish id).
        /// Request Flow: Client API GET -> RegistrationController.GetRegistrationLink() -> IRegistrationService.GetLinkAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on New Registrations.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRegistrationService.GetLinkAsync().
        /// Response Details: Standard ResultArgs holding RegistrationLinkResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The key and the switch.</returns>
        /// <response code="200">The key.</response>
        /// <response code="403">No right on New Registrations.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetRegistrationLink)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Registration.GetRegistrationLinkSummary, Description = ParishSwaggerOperationDocs.Registration.GetRegistrationLinkDescription)]
        public async Task<IActionResult> GetRegistrationLink()
        {
            return ApiResultArgs(await service.GetLinkAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the families of the parish for the family a registered member joins.
        /// </summary>
        /// <remarks>
        /// Purpose: The Family select of the approval of a member registration.
        /// Request Flow: Client API GET -> RegistrationController.SearchRegistrationFamilies() -> IRegistrationService.SearchFamiliesAsync() -> Database.
        /// Validation Details: RegistrationFamilyQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on New Registrations.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRegistrationService.SearchFamiliesAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of RegistrationFamilyResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging and the search.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on New Registrations.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.SearchRegistrationFamilies)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Registration.SearchRegistrationFamiliesSummary, Description = ParishSwaggerOperationDocs.Registration.SearchRegistrationFamiliesDescription)]
        public async Task<IActionResult> SearchRegistrationFamilies([FromQuery] RegistrationFamilyQueryDTO query)
        {
            return ApiResultArgs(await service.SearchFamiliesAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Approves a waiting registration of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve action of the Family Requests and Member Requests tabs.
        /// Request Flow: Client API PUT -> RegistrationController.ApproveRegistration() -> IRegistrationService.ApproveAsync() -> Database.
        /// Validation Details: RegistrationApproveDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on New Registrations.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRegistrationService.ApproveAsync().
        /// Response Details: Standard ResultArgs holding the family identifier with status 200, or 400, 401, 403, 404, 409, 422, 500. The family is optional for a
        /// member registration: without it the member becomes the head of a one-person family named after the member (P61).
        /// </remarks>
        /// <param name="input">The registration and the family of a member (none makes a one-person family).</param>
        /// <returns>The outcome and the family identifier (joined or made).</returns>
        /// <response code="200">Approved.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on New Registrations.</response>
        /// <response code="404">No such registration in the parish.</response>
        /// <response code="409">Already decided, the e-mail or a generated id is used, or the family is inactive.</response>
        /// <response code="422">The family is not of the parish, or a member registration without an address is approved without a family.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.ApproveRegistration)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Registration.ApproveRegistrationSummary, Description = ParishSwaggerOperationDocs.Registration.ApproveRegistrationDescription)]
        public async Task<IActionResult> ApproveRegistration([FromBody] RegistrationApproveDTO input)
        {
            return ApiResultArgs(await service.ApproveAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Rejects a waiting registration of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reject action of the Family Requests and Member Requests tabs.
        /// Request Flow: Client API PUT -> RegistrationController.RejectRegistration() -> IRegistrationService.RejectAsync() -> Database.
        /// Validation Details: RegistrationRejectDTOValidator runs before the action (the reason is required); FeatureAccessFilter checks the Read/Write right on New
        /// Registrations.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRegistrationService.RejectAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The registration and the reason.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Rejected.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on New Registrations.</response>
        /// <response code="404">No such registration in the parish.</response>
        /// <response code="409">The registration was already decided.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.RejectRegistration)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Registration.RejectRegistrationSummary, Description = ParishSwaggerOperationDocs.Registration.RejectRegistrationDescription)]
        public async Task<IActionResult> RejectRegistration([FromBody] RegistrationRejectDTO input)
        {
            return ApiResultArgs(await service.RejectAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Turns the public registration link of the parish on or off.
        /// </summary>
        /// <remarks>
        /// Purpose: The Enable Registration Link switch of New Registrations, saved on every toggle (owner request 2026-12-11; it was on General Settings).
        /// Request Flow: Client API PUT -> RegistrationController.SetRegistrationLink() -> IRegistrationService.SetLinkAsync() -> Database.
        /// Validation Details: RegistrationLinkDTOValidator runs before the action (the value is required); FeatureAccessFilter checks the Read/Write right on New
        /// Registrations.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRegistrationService.SetLinkAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The switch value.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on New Registrations.</response>
        /// <response code="404">The parish is gone or is a mission parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.SetRegistrationLink)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Registration.SetRegistrationLinkSummary, Description = ParishSwaggerOperationDocs.Registration.SetRegistrationLinkDescription)]
        public async Task<IActionResult> SetRegistrationLink([FromBody] RegistrationLinkDTO input)
        {
            return ApiResultArgs(await service.SetLinkAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
