namespace CatholicConnect.Parish.API.Controllers.Eucharist
{
    /// <summary>
    /// API controller for the Eucharist register of the Parish microservice (menu feature "Eucharist"): the entries of the signed-in user's parish, the member picker of
    /// the form and the certificate. Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IEucharistService applies the business rules and returns ResultArgs; ISacramentMemberService answers the member picker. The parish and the caller are the
    ///   token's, never values of the request (the legacy EucharistController worked by bare ids of any parish and the certificate controller was anonymous).
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Eucharist)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Eucharist.ControllerDescription)]
    public class EucharistController(IEucharistService service, ISacramentMemberService memberService): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the holy eucharist register.
        /// </summary>
        /// <remarks>
        /// Purpose: The Eucharist grid (server-side paging, search, sort and date range).
        /// Request Flow: Client API GET -> EucharistController.GetEucharists() -> IEucharistService.GetEucharistListAsync() -> Database.
        /// Validation Details: SacramentQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEucharistService.GetEucharistListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of EucharistListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and date range.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetEucharists)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Eucharist.GetEucharistsSummary, Description = ParishSwaggerOperationDocs.Eucharist.GetEucharistsDescription)]
        public async Task<IActionResult> GetEucharists([FromQuery] SacramentQueryDTO query)
        {
            return ApiResultArgs(await service.GetEucharistListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one holy eucharist entry.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: Client API GET -> EucharistController.GetEucharist() -> IEucharistService.GetEucharistByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEucharistService.GetEucharistByIdAsync().
        /// Response Details: Standard ResultArgs holding a EucharistResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The entry identifier.</param>
        /// <returns>The entry.</returns>
        /// <response code="200">The entry.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such entry in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetEucharist)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Eucharist.GetEucharistSummary, Description = ParishSwaggerOperationDocs.Eucharist.GetEucharistDescription)]
        public async Task<IActionResult> GetEucharist([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetEucharistByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the defaults of the holy eucharist form.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the Eucharist Id field only when the parish types its codes, and prefill the place and the minister.
        /// Request Flow: Client API GET -> EucharistController.GetEucharistOptions() -> IEucharistService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEucharistService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding a SacramentOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The defaults.</returns>
        /// <response code="200">The defaults.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetEucharistOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Eucharist.GetEucharistOptionsSummary, Description = ParishSwaggerOperationDocs.Eucharist.GetEucharistOptionsDescription)]
        public async Task<IActionResult> GetEucharistOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the members of the parish for the holy eucharist form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Member select of the form (server-side search).
        /// Request Flow: Client API GET -> EucharistController.SearchEucharistMembers() -> ISacramentMemberService.SearchMembersAsync() -> Database.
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
        [ActionName(ApiActionName.Parish.SearchEucharistMembers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Eucharist.SearchEucharistMembersSummary, Description = ParishSwaggerOperationDocs.Eucharist.SearchEucharistMembersDescription)]
        public async Task<IActionResult> SearchEucharistMembers([FromQuery] SacramentMemberQueryDTO query)
        {
            return ApiResultArgs(await memberService.SearchMembersAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one member of the parish to prefill the holy eucharist form.
        /// </summary>
        /// <remarks>
        /// Purpose: Prefill the names and the parents (from the member's baptism) when a member is chosen.
        /// Request Flow: Client API GET -> EucharistController.GetEucharistMember() -> ISacramentMemberService.GetMemberAsync() -> Database.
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
        [ActionName(ApiActionName.Parish.GetEucharistMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Eucharist.GetEucharistMemberSummary, Description = ParishSwaggerOperationDocs.Eucharist.GetEucharistMemberDescription)]
        public async Task<IActionResult> GetEucharistMember([FromQuery] int memberId)
        {
            return ApiResultArgs(await memberService.GetMemberAsync(memberId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the data of a holy eucharist certificate.
        /// </summary>
        /// <remarks>
        /// Purpose: The certificate print page (printed by the browser; nothing is stored).
        /// Request Flow: Client API GET -> EucharistController.GetEucharistCertificate() -> IEucharistService.GetCertificateAsync() -> Database and the file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEucharistService.GetCertificateAsync().
        /// Response Details: Standard ResultArgs holding a SacramentCertificateResult of EucharistResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The entry identifier.</param>
        /// <returns>The certificate data.</returns>
        /// <response code="200">The certificate data.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such entry in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetEucharistCertificate)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Eucharist.GetEucharistCertificateSummary, Description = ParishSwaggerOperationDocs.Eucharist.GetEucharistCertificateDescription)]
        public async Task<IActionResult> GetEucharistCertificate([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetCertificateAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a holy eucharist entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> EucharistController.SaveEucharist() -> IEucharistService.AddEucharistAsync() -> Database.
        /// Validation Details: EucharistDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEucharistService.AddEucharistAsync().
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="409">The id is used, or the member already has a holy eucharist entry.</response>
        /// <response code="422">The id is required, the member is not of the parish, or the member has no baptism.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveEucharist)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Eucharist.SaveEucharistSummary, Description = ParishSwaggerOperationDocs.Eucharist.SaveEucharistDescription)]
        public async Task<IActionResult> SaveEucharist([FromBody] EucharistDTO input)
        {
            return ApiResultArgs(await service.AddEucharistAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a holy eucharist entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> EucharistController.UpdateEucharist() -> IEucharistService.UpdateEucharistAsync() -> Database.
        /// Validation Details: EucharistUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEucharistService.UpdateEucharistAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such entry in the parish.</response>
        /// <response code="409">The member already has another holy eucharist entry.</response>
        /// <response code="422">The member is not of the parish, or the new member has no baptism.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateEucharist)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Eucharist.UpdateEucharistSummary, Description = ParishSwaggerOperationDocs.Eucharist.UpdateEucharistDescription)]
        public async Task<IActionResult> UpdateEucharist([FromBody] EucharistUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateEucharistAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a holy eucharist entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> EucharistController.DeleteEucharist() -> IEucharistService.DeleteEucharistAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEucharistService.DeleteEucharistAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The entry identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such entry in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteEucharist)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Eucharist.DeleteEucharistSummary, Description = ParishSwaggerOperationDocs.Eucharist.DeleteEucharistDescription)]
        public async Task<IActionResult> DeleteEucharist([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteEucharistAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
