namespace CatholicConnect.Parish.API.Controllers.Confirmation
{
    /// <summary>
    /// API controller for the Confirmation register of the Parish microservice (menu feature "Confirmation"): the entries of the signed-in user's parish, the member picker of
    /// the form and the certificate. Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IConfirmationService applies the business rules and returns ResultArgs; ISacramentMemberService answers the member picker. The parish and the caller are the
    ///   token's, never values of the request (the legacy ConfirmationController and the certificate controller were anonymous and worked by bare ids).
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Confirmation)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Confirmation.ControllerDescription)]
    public class ConfirmationController(IConfirmationService service, ISacramentMemberService memberService): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the confirmation register.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirmation grid (server-side paging, search, sort and date range).
        /// Request Flow: Client API GET -> ConfirmationController.GetConfirmations() -> IConfirmationService.GetConfirmationListAsync() -> Database.
        /// Validation Details: SacramentQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IConfirmationService.GetConfirmationListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of ConfirmationListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and date range.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetConfirmations)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Confirmation.GetConfirmationsSummary, Description = ParishSwaggerOperationDocs.Confirmation.GetConfirmationsDescription)]
        public async Task<IActionResult> GetConfirmations([FromQuery] SacramentQueryDTO query)
        {
            return ApiResultArgs(await service.GetConfirmationListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one confirmation entry.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: Client API GET -> ConfirmationController.GetConfirmation() -> IConfirmationService.GetConfirmationByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IConfirmationService.GetConfirmationByIdAsync().
        /// Response Details: Standard ResultArgs holding a ConfirmationResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The entry identifier.</param>
        /// <returns>The entry.</returns>
        /// <response code="200">The entry.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such entry in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetConfirmation)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Confirmation.GetConfirmationSummary, Description = ParishSwaggerOperationDocs.Confirmation.GetConfirmationDescription)]
        public async Task<IActionResult> GetConfirmation([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetConfirmationByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the defaults of the confirmation form.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the Confirmation Id field only when the parish types its codes, and prefill the place and the minister.
        /// Request Flow: Client API GET -> ConfirmationController.GetConfirmationOptions() -> IConfirmationService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IConfirmationService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding a SacramentOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The defaults.</returns>
        /// <response code="200">The defaults.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetConfirmationOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Confirmation.GetConfirmationOptionsSummary, Description = ParishSwaggerOperationDocs.Confirmation.GetConfirmationOptionsDescription)]
        public async Task<IActionResult> GetConfirmationOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the members of the parish for the confirmation form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Member select of the form (server-side search).
        /// Request Flow: Client API GET -> ConfirmationController.SearchConfirmationMembers() -> ISacramentMemberService.SearchMembersAsync() -> Database.
        /// Validation Details: SacramentMemberQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentMemberService.SearchMembersAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PersonSearchResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging and the search.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature, or a parishioner.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.SearchConfirmationMembers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Confirmation.SearchConfirmationMembersSummary, Description = ParishSwaggerOperationDocs.Confirmation.SearchConfirmationMembersDescription)]
        public async Task<IActionResult> SearchConfirmationMembers([FromQuery] SacramentMemberQueryDTO query)
        {
            return ApiResultArgs(await memberService.SearchMembersAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one member of the parish to prefill the confirmation form.
        /// </summary>
        /// <remarks>
        /// Purpose: Prefill the names and the parents (from the member's baptism) when a member is chosen.
        /// Request Flow: Client API GET -> ConfirmationController.GetConfirmationMember() -> ISacramentMemberService.GetMemberAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentMemberService.GetMemberAsync().
        /// Response Details: Standard ResultArgs holding a SacramentMemberResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="memberId">The member identifier.</param>
        /// <returns>The member.</returns>
        /// <response code="200">The member.</response>
        /// <response code="403">No right on the feature, or a parishioner.</response>
        /// <response code="404">No such member in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetConfirmationMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Confirmation.GetConfirmationMemberSummary, Description = ParishSwaggerOperationDocs.Confirmation.GetConfirmationMemberDescription)]
        public async Task<IActionResult> GetConfirmationMember([FromQuery] int memberId)
        {
            return ApiResultArgs(await memberService.GetMemberAsync(memberId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the data of a confirmation certificate.
        /// </summary>
        /// <remarks>
        /// Purpose: The certificate print page (printed by the browser; nothing is stored).
        /// Request Flow: Client API GET -> ConfirmationController.GetConfirmationCertificate() -> IConfirmationService.GetCertificateAsync() -> Database and the file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IConfirmationService.GetCertificateAsync().
        /// Response Details: Standard ResultArgs holding a SacramentCertificateResult of ConfirmationResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The entry identifier.</param>
        /// <returns>The certificate data.</returns>
        /// <response code="200">The certificate data.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such entry in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetConfirmationCertificate)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Confirmation.GetConfirmationCertificateSummary, Description = ParishSwaggerOperationDocs.Confirmation.GetConfirmationCertificateDescription)]
        public async Task<IActionResult> GetConfirmationCertificate([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetCertificateAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a confirmation entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> ConfirmationController.SaveConfirmation() -> IConfirmationService.AddConfirmationAsync() -> Database.
        /// Validation Details: ConfirmationDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IConfirmationService.AddConfirmationAsync().
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="409">The id is used, or the member already has a confirmation entry.</response>
        /// <response code="422">The id is required, the member is not of the parish, or the member has no baptism.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveConfirmation)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Confirmation.SaveConfirmationSummary, Description = ParishSwaggerOperationDocs.Confirmation.SaveConfirmationDescription)]
        public async Task<IActionResult> SaveConfirmation([FromBody] ConfirmationDTO input)
        {
            return ApiResultArgs(await service.AddConfirmationAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a confirmation entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> ConfirmationController.UpdateConfirmation() -> IConfirmationService.UpdateConfirmationAsync() -> Database.
        /// Validation Details: ConfirmationUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IConfirmationService.UpdateConfirmationAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such entry in the parish.</response>
        /// <response code="409">The member already has another confirmation entry.</response>
        /// <response code="422">The member is not of the parish, or the new member has no baptism.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateConfirmation)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Confirmation.UpdateConfirmationSummary, Description = ParishSwaggerOperationDocs.Confirmation.UpdateConfirmationDescription)]
        public async Task<IActionResult> UpdateConfirmation([FromBody] ConfirmationUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateConfirmationAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a confirmation entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> ConfirmationController.DeleteConfirmation() -> IConfirmationService.DeleteConfirmationAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IConfirmationService.DeleteConfirmationAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The entry identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such entry in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteConfirmation)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Confirmation.DeleteConfirmationSummary, Description = ParishSwaggerOperationDocs.Confirmation.DeleteConfirmationDescription)]
        public async Task<IActionResult> DeleteConfirmation([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteConfirmationAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
