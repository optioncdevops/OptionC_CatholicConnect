namespace CatholicConnect.Parish.API.Controllers.Baptism
{
    /// <summary>
    /// API controller for the Baptism register of the Parish microservice (menu feature "Baptism"): the entries of the signed-in user's parish, the member picker of
    /// the form and the certificate. Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IBaptismService applies the business rules and returns ResultArgs; ISacramentMemberService answers the member picker. The parish and the caller are the
    ///   token's, never values of the request (the legacy BaptismController and the certificate controller were anonymous and worked by bare ids).
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Baptism)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Baptism.ControllerDescription)]
    public class BaptismController(IBaptismService service, ISacramentMemberService memberService): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the baptism register.
        /// </summary>
        /// <remarks>
        /// Purpose: The Baptism grid (server-side paging, search, sort and date range).
        /// Request Flow: Client API GET -> BaptismController.GetBaptisms() -> IBaptismService.GetBaptismListAsync() -> Database.
        /// Validation Details: SacramentQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBaptismService.GetBaptismListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of BaptismListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and date range.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetBaptisms)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Baptism.GetBaptismsSummary, Description = ParishSwaggerOperationDocs.Baptism.GetBaptismsDescription)]
        public async Task<IActionResult> GetBaptisms([FromQuery] SacramentQueryDTO query)
        {
            return ApiResultArgs(await service.GetBaptismListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one baptism entry.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: Client API GET -> BaptismController.GetBaptism() -> IBaptismService.GetBaptismByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBaptismService.GetBaptismByIdAsync().
        /// Response Details: Standard ResultArgs holding a BaptismResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The entry identifier.</param>
        /// <returns>The entry.</returns>
        /// <response code="200">The entry.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such entry in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetBaptism)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Baptism.GetBaptismSummary, Description = ParishSwaggerOperationDocs.Baptism.GetBaptismDescription)]
        public async Task<IActionResult> GetBaptism([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetBaptismByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the defaults of the baptism form.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the Baptism Id field only when the parish types its codes, and prefill the place and the minister.
        /// Request Flow: Client API GET -> BaptismController.GetBaptismOptions() -> IBaptismService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBaptismService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding a SacramentOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The defaults.</returns>
        /// <response code="200">The defaults.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetBaptismOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Baptism.GetBaptismOptionsSummary, Description = ParishSwaggerOperationDocs.Baptism.GetBaptismOptionsDescription)]
        public async Task<IActionResult> GetBaptismOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the members of the parish for the baptism form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Member select of the form (server-side search).
        /// Request Flow: Client API GET -> BaptismController.SearchBaptismMembers() -> ISacramentMemberService.SearchMembersAsync() -> Database.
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
        [ActionName(ApiActionName.Parish.SearchBaptismMembers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Baptism.SearchBaptismMembersSummary, Description = ParishSwaggerOperationDocs.Baptism.SearchBaptismMembersDescription)]
        public async Task<IActionResult> SearchBaptismMembers([FromQuery] SacramentMemberQueryDTO query)
        {
            return ApiResultArgs(await memberService.SearchMembersAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one member of the parish to prefill the baptism form.
        /// </summary>
        /// <remarks>
        /// Purpose: Prefill the names, gender and date of birth when a member is chosen.
        /// Request Flow: Client API GET -> BaptismController.GetBaptismMember() -> ISacramentMemberService.GetMemberAsync() -> Database.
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
        [ActionName(ApiActionName.Parish.GetBaptismMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Baptism.GetBaptismMemberSummary, Description = ParishSwaggerOperationDocs.Baptism.GetBaptismMemberDescription)]
        public async Task<IActionResult> GetBaptismMember([FromQuery] int memberId)
        {
            return ApiResultArgs(await memberService.GetMemberAsync(memberId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the data of a baptism certificate.
        /// </summary>
        /// <remarks>
        /// Purpose: The certificate print page (printed by the browser; nothing is stored).
        /// Request Flow: Client API GET -> BaptismController.GetBaptismCertificate() -> IBaptismService.GetCertificateAsync() -> Database and the file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBaptismService.GetCertificateAsync().
        /// Response Details: Standard ResultArgs holding a SacramentCertificateResult of BaptismResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The entry identifier.</param>
        /// <returns>The certificate data.</returns>
        /// <response code="200">The certificate data.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such entry in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetBaptismCertificate)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Baptism.GetBaptismCertificateSummary, Description = ParishSwaggerOperationDocs.Baptism.GetBaptismCertificateDescription)]
        public async Task<IActionResult> GetBaptismCertificate([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetCertificateAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a baptism entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> BaptismController.SaveBaptism() -> IBaptismService.AddBaptismAsync() -> Database.
        /// Validation Details: BaptismDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBaptismService.AddBaptismAsync().
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="409">The id is used, or the member already has a baptism.</response>
        /// <response code="422">The id is required, or the member is not of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveBaptism)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Baptism.SaveBaptismSummary, Description = ParishSwaggerOperationDocs.Baptism.SaveBaptismDescription)]
        public async Task<IActionResult> SaveBaptism([FromBody] BaptismDTO input)
        {
            return ApiResultArgs(await service.AddBaptismAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a baptism entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> BaptismController.UpdateBaptism() -> IBaptismService.UpdateBaptismAsync() -> Database.
        /// Validation Details: BaptismUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBaptismService.UpdateBaptismAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such entry in the parish.</response>
        /// <response code="409">The member already has another baptism, or the member is changed while it has a later sacrament entry.</response>
        /// <response code="422">The member is not of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateBaptism)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Baptism.UpdateBaptismSummary, Description = ParishSwaggerOperationDocs.Baptism.UpdateBaptismDescription)]
        public async Task<IActionResult> UpdateBaptism([FromBody] BaptismUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateBaptismAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a baptism entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> BaptismController.DeleteBaptism() -> IBaptismService.DeleteBaptismAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBaptismService.DeleteBaptismAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The entry identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such entry in the parish.</response>
        /// <response code="409">The member has a live eucharist, confirmation or matrimony entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteBaptism)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Baptism.DeleteBaptismSummary, Description = ParishSwaggerOperationDocs.Baptism.DeleteBaptismDescription)]
        public async Task<IActionResult> DeleteBaptism([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteBaptismAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
