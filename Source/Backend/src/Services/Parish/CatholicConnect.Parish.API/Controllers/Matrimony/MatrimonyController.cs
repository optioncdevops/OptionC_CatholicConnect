namespace CatholicConnect.Parish.API.Controllers.Matrimony
{
    /// <summary>
    /// API controller for the matrimony register of the Parish microservice (menu feature "Matrimony"): the entries of the signed-in user's parish, the member picker of
    /// the form and the certificate. Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IMatrimonyService applies the business rules and returns ResultArgs; ISacramentMemberService answers the member picker. The parish and the caller are the
    ///   token's, never values of the request (the legacy MatrimonyController deleted by bare ids of any parish, linked one spouse only, and the certificate controller
    ///   was anonymous).
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Matrimony)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Matrimony.ControllerDescription)]
    public class MatrimonyController(IMatrimonyService service, ISacramentMemberService memberService): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the matrimony register.
        /// </summary>
        /// <remarks>
        /// Purpose: The Matrimony grid (server-side paging, search, sort and date range).
        /// Request Flow: Client API GET -> MatrimonyController.GetMatrimonies() -> IMatrimonyService.GetMatrimonyListAsync() -> Database.
        /// Validation Details: SacramentQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMatrimonyService.GetMatrimonyListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of MatrimonyListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and date range.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMatrimonies)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Matrimony.GetMatrimoniesSummary, Description = ParishSwaggerOperationDocs.Matrimony.GetMatrimoniesDescription)]
        public async Task<IActionResult> GetMatrimonies([FromQuery] SacramentQueryDTO query)
        {
            return ApiResultArgs(await service.GetMatrimonyListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one matrimony entry.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: Client API GET -> MatrimonyController.GetMatrimony() -> IMatrimonyService.GetMatrimonyByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMatrimonyService.GetMatrimonyByIdAsync().
        /// Response Details: Standard ResultArgs holding a MatrimonyResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The entry identifier.</param>
        /// <returns>The entry.</returns>
        /// <response code="200">The entry.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such entry in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMatrimony)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Matrimony.GetMatrimonySummary, Description = ParishSwaggerOperationDocs.Matrimony.GetMatrimonyDescription)]
        public async Task<IActionResult> GetMatrimony([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetMatrimonyByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the defaults of the matrimony form.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the Matrimony Id field only when the parish types its codes, and prefill the place and the minister.
        /// Request Flow: Client API GET -> MatrimonyController.GetMatrimonyOptions() -> IMatrimonyService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMatrimonyService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding a SacramentOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The defaults.</returns>
        /// <response code="200">The defaults.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMatrimonyOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Matrimony.GetMatrimonyOptionsSummary, Description = ParishSwaggerOperationDocs.Matrimony.GetMatrimonyOptionsDescription)]
        public async Task<IActionResult> GetMatrimonyOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the members of the parish for the matrimony form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Groom Member and Bride Member selects of the form (server-side search).
        /// Request Flow: Client API GET -> MatrimonyController.SearchMatrimonyMembers() -> ISacramentMemberService.SearchMembersAsync() -> Database.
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
        [ActionName(ApiActionName.Parish.SearchMatrimonyMembers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Matrimony.SearchMatrimonyMembersSummary, Description = ParishSwaggerOperationDocs.Matrimony.SearchMatrimonyMembersDescription)]
        public async Task<IActionResult> SearchMatrimonyMembers([FromQuery] SacramentMemberQueryDTO query)
        {
            return ApiResultArgs(await memberService.SearchMembersAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one member of the parish to prefill the groom or the bride of the matrimony form.
        /// </summary>
        /// <remarks>
        /// Purpose: Prefill the names, the date of birth and the parents (from the member's baptism) of a spouse when a member is chosen.
        /// Request Flow: Client API GET -> MatrimonyController.GetMatrimonyMember() -> ISacramentMemberService.GetMemberAsync() -> Database.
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
        [ActionName(ApiActionName.Parish.GetMatrimonyMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Matrimony.GetMatrimonyMemberSummary, Description = ParishSwaggerOperationDocs.Matrimony.GetMatrimonyMemberDescription)]
        public async Task<IActionResult> GetMatrimonyMember([FromQuery] int memberId)
        {
            return ApiResultArgs(await memberService.GetMemberAsync(memberId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the data of a matrimony certificate.
        /// </summary>
        /// <remarks>
        /// Purpose: The certificate print page (printed by the browser; nothing is stored).
        /// Request Flow: Client API GET -> MatrimonyController.GetMatrimonyCertificate() -> IMatrimonyService.GetCertificateAsync() -> Database and the file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMatrimonyService.GetCertificateAsync().
        /// Response Details: Standard ResultArgs holding a SacramentCertificateResult of MatrimonyResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The entry identifier.</param>
        /// <returns>The certificate data.</returns>
        /// <response code="200">The certificate data.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such entry in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMatrimonyCertificate)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Matrimony.GetMatrimonyCertificateSummary, Description = ParishSwaggerOperationDocs.Matrimony.GetMatrimonyCertificateDescription)]
        public async Task<IActionResult> GetMatrimonyCertificate([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetCertificateAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a matrimony entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> MatrimonyController.SaveMatrimony() -> IMatrimonyService.AddMatrimonyAsync() -> Database.
        /// Validation Details: MatrimonyDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMatrimonyService.AddMatrimonyAsync().
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="409">The id is used, or a spouse already has a matrimony entry on the date.</response>
        /// <response code="422">The id is required, a spouse is not of the parish, the groom and the bride are the same member, or a linked spouse has no
        /// baptism.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveMatrimony)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Matrimony.SaveMatrimonySummary, Description = ParishSwaggerOperationDocs.Matrimony.SaveMatrimonyDescription)]
        public async Task<IActionResult> SaveMatrimony([FromBody] MatrimonyDTO input)
        {
            return ApiResultArgs(await service.AddMatrimonyAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a matrimony entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> MatrimonyController.UpdateMatrimony() -> IMatrimonyService.UpdateMatrimonyAsync() -> Database.
        /// Validation Details: MatrimonyUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMatrimonyService.UpdateMatrimonyAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such entry in the parish.</response>
        /// <response code="409">A spouse already has another matrimony entry on the date.</response>
        /// <response code="422">A spouse is not of the parish, the groom and the bride are the same member, or a newly linked spouse has no baptism.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateMatrimony)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Matrimony.UpdateMatrimonySummary, Description = ParishSwaggerOperationDocs.Matrimony.UpdateMatrimonyDescription)]
        public async Task<IActionResult> UpdateMatrimony([FromBody] MatrimonyUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateMatrimonyAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a matrimony entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> MatrimonyController.DeleteMatrimony() -> IMatrimonyService.DeleteMatrimonyAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMatrimonyService.DeleteMatrimonyAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The entry identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such entry in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteMatrimony)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Matrimony.DeleteMatrimonySummary, Description = ParishSwaggerOperationDocs.Matrimony.DeleteMatrimonyDescription)]
        public async Task<IActionResult> DeleteMatrimony([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteMatrimonyAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
